using Moq;
using OSK.Petra.Abilities.Events;
using OSK.Petra.Abilities.Internal.Services;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Probabilities.Ports;
using OSK.Petra.Provisions.Models;

namespace OSK.Petra.Abilities.UnitTests.Internal.Services;

public class AbilityHandlerTests
{
    #region Variables

    private static readonly Guid ManaId = Guid.NewGuid();

    private readonly Mock<IProbabilityRoller> _mockProbabilityRoller;
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly Mock<IAbilityUser> _mockUser;
    private readonly Mock<IAbility> _mockAbility;
    private readonly Mock<IEffect> _mockEffect;
    private readonly Mock<IAbilityTargetProvider> _mockTargetProvider;
    private readonly EffectDetails _effectDetails;
    private readonly List<IAbilityTarget> _targets = [];
    private readonly List<IAbilityModifier> _modifiers = [];
    private readonly List<AbilityUserEvent> _events = [];
    private readonly AbilityDetails _details;
    private readonly AbilityManager _manager;
    private readonly AbilityHandler _sut;

    #endregion

    #region Constructors

    public AbilityHandlerTests()
    {
        _mockProbabilityRoller = new Mock<IProbabilityRoller>();
        _mockServiceProvider = new Mock<IServiceProvider>();

        _mockEffect = new Mock<IEffect>();
        _effectDetails = new EffectDetails { Effect = _mockEffect.Object };

        _mockAbility = new Mock<IAbility>();
        _mockAbility.Setup(ability => ability.Id).Returns(Guid.NewGuid());

        _mockTargetProvider = new Mock<IAbilityTargetProvider>();
        _mockTargetProvider.Setup(provider => provider.IsReady).Returns(true);
        _mockTargetProvider.Setup(provider => provider.GetTargets()).Returns(() => _targets);

        _details = new AbilityDetails
        {
            Ability = _mockAbility.Object,
            RequiredProvisions = [new Provision(ManaId, 10)],
            TargetProvider = _mockTargetProvider.Object,
            Effects = [_effectDetails]
        };

        _mockUser = new Mock<IAbilityUser>();
        _mockUser.Setup(user => user.GetAbilityDetails()).Returns([]);
        _mockUser.Setup(user => user.GetAbilityModifiers()).Returns(() => _modifiers);
        _mockUser.Setup(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), It.IsAny<bool>()))
            .Returns(ProvisionExpenditureSummary.Empty);

        var system = new AbilitySystem(_mockProbabilityRoller.Object, _mockServiceProvider.Object);
        _manager = new AbilityManager(_mockUser.Object, system, _mockProbabilityRoller.Object, _mockServiceProvider.Object);
        _manager.AbilityEvent += abilityEvent => _events.Add(abilityEvent);

        _sut = new AbilityHandler(_manager, _details, _mockProbabilityRoller.Object, _mockServiceProvider.Object);
    }

    #endregion

    #region IsDisabled

    [Fact]
    public void IsDisabled_ActiveAbility_ReturnsFalse()
    {
        // Arrange

        // Act
        var isDisabled = _sut.IsDisabled;

        // Assert
        Assert.False(isDisabled);
    }

    [Fact]
    public void IsDisabled_PassiveAbility_ReturnsTrue()
    {
        // Arrange
        _mockAbility.Setup(ability => ability.IsPassive).Returns(true);

        // Act
        var isDisabled = _sut.IsDisabled;

        // Assert
        Assert.True(isDisabled);
    }

    #endregion

    #region CurrentExecution

    [Fact]
    public void CurrentExecution_NotExecuting_ReturnsNull()
    {
        // Arrange

        // Act
        var execution = _sut.CurrentExecution;

        // Assert
        Assert.Null(execution);
    }

    [Fact]
    public void CurrentExecution_ExecutionTimePartlyElapsed_ReturnsTotalAndRemainingTime()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(3);
        _sut.Execute();
        _sut.Update(TimeSpan.FromSeconds(1));

        // Act
        var execution = _sut.CurrentExecution;

        // Assert
        Assert.NotNull(execution);
        Assert.Equal(TimeSpan.FromSeconds(3), execution.ExecutionTime);
        Assert.Equal(TimeSpan.FromSeconds(2), execution.RemainingTime);
        Assert.False(execution.IsAwaitingTargets);
    }

    [Fact]
    public void CurrentExecution_ExecutionTimeOvershotWhileAwaitingTargets_ReturnsZeroRemainingTimeAndAwaitingTargets()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _mockTargetProvider.Setup(provider => provider.IsReady).Returns(false);
        _sut.Execute();
        _sut.Update(TimeSpan.FromSeconds(5));

        // Act
        var execution = _sut.CurrentExecution;

        // Assert
        Assert.NotNull(execution);
        Assert.Equal(TimeSpan.Zero, execution.RemainingTime);
        Assert.True(execution.IsAwaitingTargets);
    }

    [Fact]
    public void CurrentExecution_ExecutionCompleted_ReturnsNull()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _sut.Execute();
        _sut.Update(TimeSpan.FromSeconds(2));

        // Act
        var execution = _sut.CurrentExecution;

        // Assert
        Assert.Null(execution);
    }

    #endregion

    #region ValidateProvisions

    [Fact]
    public void ValidateProvisions_GuaranteedModifier_ChecksModifiedProvisionsWithoutSpending()
    {
        // Arrange
        _modifiers.Add(CreateCostModifier(chance: null, cost: 4).Object);

        // Act
        _sut.ValidateProvisions();

        // Assert
        _mockUser.Verify(user => user.TryExpendProvisions(_mockAbility.Object,
            It.Is<IEnumerable<Provision>>(provisions => provisions.Single().Amount == 4), false), Times.Once);
    }

    [Fact]
    public void ValidateProvisions_ChanceModifier_SkipsModifierWithoutRolling()
    {
        // Arrange
        var mockModifier = CreateCostModifier(chance: 0.5, cost: 4);
        _modifiers.Add(mockModifier.Object);

        // Act
        _sut.ValidateProvisions();

        // Assert
        mockModifier.Verify(modifier => modifier.Modify(It.IsAny<IAbilityExecutionContext>()), Times.Never);
        _mockProbabilityRoller.Verify(roller => roller.Roll(It.IsAny<double>(), It.IsAny<double>()), Times.Never);
    }

    [Fact]
    public void ValidateProvisions_InsufficientProvisions_ReturnsUserSummary()
    {
        // Arrange
        var summary = CreateInsufficientSummary();
        _mockUser.Setup(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), false)).Returns(summary);

        // Act
        var result = _sut.ValidateProvisions();

        // Assert
        Assert.Same(summary, result);
    }

    #endregion

    #region Execute

    [Fact]
    public void Execute_PassiveAbility_ReturnsDisabled()
    {
        // Arrange
        _mockAbility.Setup(ability => ability.IsPassive).Returns(true);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Disabled, result.Status);
        Assert.Empty(_events);
    }

    [Fact]
    public void Execute_AlreadyExecuting_ReturnsAlreadyExecuting()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _sut.Execute();

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.AlreadyExecuting, result.Status);
    }

    [Fact]
    public void Execute_CooldownRemaining_ReturnsCooldownPeriod()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5) };
        _sut.Execute();
        _events.Clear();

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.CooldownPeriod, result.Status);
        Assert.Empty(_events);
    }

    [Fact]
    public void Execute_InsufficientProvisions_ReturnsInsufficientProvisionsWithoutStarting()
    {
        // Arrange
        var summary = CreateInsufficientSummary();
        _mockUser.Setup(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), true)).Returns(summary);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.InsufficientProvisions, result.Status);
        Assert.Same(summary, result.ExpenditureResult);
        Assert.False(_sut.IsExecuting);
        Assert.Empty(_events);
    }

    [Fact]
    public void Execute_TargetedEffectWithoutTargets_FailsWithInvalidTargetSelectorAndKeepsSpend()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        _targets.Add(CreateTarget(false).Object);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.InvalidTargetSelector, result.Status);
        Assert.Equal(AbilityExecutionStatusCode.InvalidTargetSelector, Assert.IsType<AbilityFailedEvent>(_events.Last()).StatusCode);
        _mockUser.Verify(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), true), Times.Once);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Execute_TargetedEffectWithMixedTargets_AppliesEffectToTargetableTargetsOnly()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        var targetable = CreateTarget(true).Object;
        _targets.AddRange([targetable, CreateTarget(false).Object]);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Applied, result.Status);
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target == targetable)), Times.Once);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
    }

    [Fact]
    public void Execute_TargetedEffectWithMultipleTargets_AppliesEffectToEachTarget()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        _targets.AddRange([CreateTarget(true).Object, CreateTarget(true).Object]);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Exactly(2));
        Assert.Equal(2, _events.OfType<AbilityAppliedEvent>().Count());
    }

    [Fact]
    public void Execute_TargetlessEffectWithoutTargets_AppliesEffectWithoutTarget()
    {
        // Arrange

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Applied, result.Status);
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target == null)), Times.Once);
        Assert.Null(Assert.Single(_events.OfType<AbilityAppliedEvent>()).Target);
    }

    [Fact]
    public void Execute_TargetedAndTargetlessEffectsWithMultipleTargets_AppliesTargetlessEffectOnce()
    {
        // Arrange
        var mockTargetedEffect = new Mock<IEffect>();
        mockTargetedEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        _details.Effects.Add(new EffectDetails { Effect = mockTargetedEffect.Object });
        _targets.AddRange([CreateTarget(true).Object, CreateTarget(true).Object]);

        // Act
        _sut.Execute();

        // Assert
        mockTargetedEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target != null)), Times.Exactly(2));
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target == null)), Times.Once);
    }

    [Fact]
    public void Execute_ValidTarget_SpendsProvisionsAppliesEffectAndRaisesEventsInOrder()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        var target = CreateTarget(true).Object;
        _targets.Add(target);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Applied, result.Status);
        _mockUser.Verify(user => user.TryExpendProvisions(_mockAbility.Object, It.IsAny<IEnumerable<Provision>>(), true), Times.Once);
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context =>
            context.Target == target && context.Initiator == _mockUser.Object && context.AppliedEffect == _mockEffect.Object)), Times.Once);
        Assert.Collection(_events,
            abilityEvent => Assert.IsType<AbilityExecutionStartedEvent>(abilityEvent),
            abilityEvent => Assert.Same(target, Assert.IsType<AbilityAppliedEvent>(abilityEvent).Target),
            abilityEvent => Assert.IsType<AbilityEffectExecutionStartedEvent>(abilityEvent),
            abilityEvent => Assert.IsType<AbilityEffectAppliedEvent>(abilityEvent));
    }

    [Fact]
    public void Execute_OptionsTargetProvider_UsesOptionsProviderInsteadOfDetailsProvider()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        var target = CreateTarget(true).Object;
        var mockOptionsProvider = new Mock<IAbilityTargetProvider>();
        mockOptionsProvider.Setup(provider => provider.IsReady).Returns(true);
        mockOptionsProvider.Setup(provider => provider.GetTargets()).Returns([target]);

        // Act
        _sut.Execute(new AbilityExecutionOptions { TargetProvider = mockOptionsProvider.Object });

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target == target)), Times.Once);
        _mockTargetProvider.Verify(provider => provider.GetTargets(), Times.Never);
    }

    [Fact]
    public void Execute_ExecutionTime_SpendsProvisionsAndReturnsDelayedExecutionWithoutResolvingTargets()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.DelayedExecution, result.Status);
        Assert.True(_sut.IsExecuting);
        Assert.IsType<AbilityExecutionStartedEvent>(Assert.Single(_events));
        _mockTargetProvider.Verify(provider => provider.GetTargets(), Times.Never);
        _mockUser.Verify(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), true), Times.Once);
    }

    [Fact]
    public void Execute_TargetProviderNotReady_WaitsAndRaisesAwaitingTargetsEvent()
    {
        // Arrange
        _mockTargetProvider.Setup(provider => provider.IsReady).Returns(false);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.DelayedExecution, result.Status);
        Assert.True(_sut.IsExecuting);
        Assert.Same(_mockTargetProvider.Object, Assert.IsType<AbilityAwaitingTargetsEvent>(_events.Last()).TargetProvider);
        _mockTargetProvider.Verify(provider => provider.GetTargets(), Times.Never);
    }

    [Fact]
    public void Execute_ChanceRollFails_SpendsProvisionsStartsCooldownAndRaisesFailedEvent()
    {
        // Arrange
        _details.Chance = 0.25;
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnExecutionComplete };
        _mockProbabilityRoller.Setup(roller => roller.Roll(0d, 1d)).Returns(0.5);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.ChanceFailed, result.Status);
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.RemainingCooldown);
        _mockUser.Verify(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), true), Times.Once);
        Assert.Equal(AbilityExecutionStatusCode.ChanceFailed, Assert.IsType<AbilityFailedEvent>(_events.Last()).StatusCode);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Execute_ChanceRollSucceeds_ReturnsApplied()
    {
        // Arrange
        _details.Chance = 0.75;
        _mockProbabilityRoller.Setup(roller => roller.Roll(0d, 1d)).Returns(0.5);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Applied, result.Status);
    }

    [Theory]
    [InlineData(0d, AbilityExecutionStatusCode.ChanceFailed)]
    [InlineData(-1d, AbilityExecutionStatusCode.ChanceFailed)]
    [InlineData(1d, AbilityExecutionStatusCode.Applied)]
    [InlineData(2d, AbilityExecutionStatusCode.Applied)]
    public void Execute_ChanceOutsideRollRange_ReturnsStatusWithoutRolling(double chance, AbilityExecutionStatusCode expectedStatus)
    {
        // Arrange
        _details.Chance = chance;

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(expectedStatus, result.Status);
        _mockProbabilityRoller.Verify(roller => roller.Roll(It.IsAny<double>(), It.IsAny<double>()), Times.Never);
    }

    [Fact]
    public void Execute_AbilityWithCooldown_StartsCooldownAndRaisesEvent()
    {
        // Arrange
        var cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5) };
        _details.Cooldown = cooldown;

        // Act
        _sut.Execute();

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.RemainingCooldown);
        Assert.Same(cooldown, Assert.Single(_events.OfType<AbilityCooldownStartedEvent>()).Cooldown);
    }

    [Fact]
    public void Execute_OnExecutionStartCooldownWithExecutionTime_StartsCooldownWhenExecutionStarts()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnExecutionStart };

        // Act
        _sut.Execute();

        // Assert
        Assert.True(_sut.IsExecuting);
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.RemainingCooldown);
        Assert.Single(_events.OfType<AbilityCooldownStartedEvent>());
    }

    [Fact]
    public void Execute_OnExecutionCompleteCooldownWithExecutionTime_DoesNotStartCooldown()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnExecutionComplete };

        // Act
        _sut.Execute();

        // Assert
        Assert.Equal(TimeSpan.Zero, _sut.RemainingCooldown);
        Assert.Empty(_events.OfType<AbilityCooldownStartedEvent>());
    }

    [Fact]
    public void Execute_OnEffectEndCooldown_DoesNotStartCooldown()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Applied, result.Status);
        Assert.Equal(TimeSpan.Zero, _sut.RemainingCooldown);
        Assert.Empty(_events.OfType<AbilityCooldownStartedEvent>());
    }

    [Fact]
    public void Execute_AbilityChanceRollFails_DoesNotRollEffectChance()
    {
        // Arrange
        _details.Chance = 0.25;
        _effectDetails.Chance = 0.75;
        _mockProbabilityRoller.Setup(roller => roller.Roll(0d, 1d)).Returns(0.5);

        // Act
        _sut.Execute();

        // Assert
        _mockProbabilityRoller.Verify(roller => roller.Roll(0d, 1d), Times.Once);
        Assert.Empty(_events.OfType<AbilityEffectExecutionStartedEvent>());
    }

    [Fact]
    public void Execute_EffectChanceRollFails_SkipsEffectAndRaisesEffectFailedEvent()
    {
        // Arrange
        _effectDetails.Chance = 0.25;
        _mockProbabilityRoller.Setup(roller => roller.Roll(0d, 1d)).Returns(0.5);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Applied, result.Status);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
        Assert.Equal(AbilityExecutionStatusCode.ChanceFailed, Assert.IsType<AbilityEffectFailedEvent>(_events.Last()).StatusCode);
        Assert.Empty(_events.OfType<AbilityEffectAppliedEvent>());
    }

    [Fact]
    public void Execute_EffectChanceRollSucceeds_AppliesEffect()
    {
        // Arrange
        _effectDetails.Chance = 0.75;
        _mockProbabilityRoller.Setup(roller => roller.Roll(0d, 1d)).Returns(0.5);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
        Assert.IsType<AbilityEffectAppliedEvent>(_events.Last());
    }

    [Fact]
    public void Execute_PerTargetEffectChanceWithMultipleTargets_RollsForEachTarget()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        _effectDetails.Chance = 0.5;
        _effectDetails.ChanceScope = EffectChanceScope.PerTarget;
        var hitTarget = CreateTarget(true).Object;
        _targets.AddRange([hitTarget, CreateTarget(true).Object]);
        _mockProbabilityRoller.SetupSequence(roller => roller.Roll(0d, 1d)).Returns(0.25).Returns(0.75);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target == hitTarget)), Times.Once);
        Assert.Single(_events.OfType<AbilityEffectFailedEvent>());
    }

    [Fact]
    public void Execute_PerExecutionEffectChanceWithMultipleTargets_RollsOnceForAllTargets()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        _effectDetails.Chance = 0.5;
        _effectDetails.ChanceScope = EffectChanceScope.PerExecution;
        _targets.AddRange([CreateTarget(true).Object, CreateTarget(true).Object]);
        _mockProbabilityRoller.SetupSequence(roller => roller.Roll(0d, 1d)).Returns(0.25).Returns(0.75);

        // Act
        _sut.Execute();

        // Assert
        _mockProbabilityRoller.Verify(roller => roller.Roll(0d, 1d), Times.Once);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Exactly(2));
    }

    [Fact]
    public void Execute_PerExecutionEffectChanceFailsWithMultipleTargets_SkipsEffectForAllTargets()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        _effectDetails.Chance = 0.5;
        _effectDetails.ChanceScope = EffectChanceScope.PerExecution;
        _targets.AddRange([CreateTarget(true).Object, CreateTarget(true).Object]);
        _mockProbabilityRoller.Setup(roller => roller.Roll(0d, 1d)).Returns(0.75);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
        Assert.Equal(2, _events.OfType<AbilityEffectFailedEvent>().Count());
    }

    [Fact]
    public void Execute_ModifierChangesEffectDetails_LeavesBaseEffectDetailsUnchanged()
    {
        // Arrange
        _effectDetails.Chance = 0.25;
        var mockModifier = new Mock<IAbilityModifier>();
        mockModifier.Setup(modifier => modifier.Modify(It.IsAny<IAbilityExecutionContext>()))
            .Callback<IAbilityExecutionContext>(context => context.AbilityDetails.Effects[0].Chance = 1);
        _modifiers.Add(mockModifier.Object);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
        Assert.Equal(0.25, _effectDetails.Chance);
    }

    [Fact]
    public void Execute_ModifierChanceRollSucceeds_AppliesModifierToExecution()
    {
        // Arrange
        _modifiers.Add(CreateCostModifier(chance: 0.75, cost: 4).Object);
        _mockProbabilityRoller.Setup(roller => roller.Roll(0d, 1d)).Returns(0.5);

        // Act
        _sut.Execute();

        // Assert
        _mockUser.Verify(user => user.TryExpendProvisions(_mockAbility.Object,
            It.Is<IEnumerable<Provision>>(provisions => provisions.Single().Amount == 4), true), Times.Once);
    }

    [Fact]
    public void Execute_ModifierChanceRollFails_SkipsModifier()
    {
        // Arrange
        var mockModifier = CreateCostModifier(chance: 0.25, cost: 4);
        _modifiers.Add(mockModifier.Object);
        _mockProbabilityRoller.Setup(roller => roller.Roll(0d, 1d)).Returns(0.5);

        // Act
        _sut.Execute();

        // Assert
        mockModifier.Verify(modifier => modifier.Modify(It.IsAny<IAbilityExecutionContext>()), Times.Never);
        _mockUser.Verify(user => user.TryExpendProvisions(_mockAbility.Object,
            It.Is<IEnumerable<Provision>>(provisions => provisions.Single().Amount == 10), true), Times.Once);
    }

    [Fact]
    public void Execute_ModifierChangesDetails_LeavesBaseDetailsUnchanged()
    {
        // Arrange
        _modifiers.Add(CreateCostModifier(chance: null, cost: 4).Object);

        // Act
        _sut.Execute();

        // Assert
        Assert.Equal(10, Assert.Single(_details.RequiredProvisions).Amount);
    }

    #endregion

    #region CancelExecution

    [Fact]
    public void CancelExecution_NotExecuting_RaisesNoEvent()
    {
        // Arrange

        // Act
        _sut.CancelExecution();

        // Assert
        Assert.Empty(_events);
    }

    [Fact]
    public void CancelExecution_Executing_StopsExecutionAndRaisesCancelledEvent()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _sut.Execute();

        // Act
        _sut.CancelExecution();

        // Assert
        Assert.False(_sut.IsExecuting);
        Assert.IsType<AbilityExecutionCancelledEvent>(_events.Last());
    }

    [Fact]
    public void CancelExecution_ModifiedCost_RaisesCancelledEventWithSpentProvisions()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _modifiers.Add(CreateCostModifier(chance: null, cost: 4).Object);
        _sut.Execute();

        // Act
        _sut.CancelExecution();

        // Assert
        var cancelledEvent = Assert.IsType<AbilityExecutionCancelledEvent>(_events.Last());
        var provision = Assert.Single(cancelledEvent.SpentProvisions);
        Assert.Equal(ManaId, provision.Id);
        Assert.Equal(4, provision.Amount);
    }

    [Fact]
    public void CancelExecution_OnExecutionStartCooldown_KeepsCooldown()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnExecutionStart };
        _sut.Execute();

        // Act
        _sut.CancelExecution();

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.RemainingCooldown);
    }

    [Fact]
    public void CancelExecution_AwaitingTargets_StopsExecutionAndRaisesCancelledEvent()
    {
        // Arrange
        _mockTargetProvider.Setup(provider => provider.IsReady).Returns(false);
        _sut.Execute();

        // Act
        _sut.CancelExecution();

        // Assert
        Assert.False(_sut.IsExecuting);
        Assert.IsType<AbilityExecutionCancelledEvent>(_events.Last());
    }

    #endregion

    #region Update

    [Fact]
    public void Update_CooldownRemaining_ReducesCooldown()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5) };
        _sut.Execute();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(3), _sut.RemainingCooldown);
        Assert.DoesNotContain(_events, abilityEvent => abilityEvent is AbilityCooldownEndedEvent);
    }

    [Fact]
    public void Update_CooldownElapsed_EndsCooldownAndRaisesEvent()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5) };
        _sut.Execute();

        // Act
        _sut.Update(TimeSpan.FromSeconds(6));

        // Assert
        Assert.Equal(TimeSpan.Zero, _sut.RemainingCooldown);
        Assert.Single(_events.OfType<AbilityCooldownEndedEvent>());
    }

    [Fact]
    public void Update_ExecutionTimeRemaining_KeepsExecuting()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _sut.Execute();

        // Act
        _sut.Update(TimeSpan.FromSeconds(1));

        // Assert
        Assert.True(_sut.IsExecuting);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Update_ExecutionTimeElapsed_ResolvesTargetsAndCompletesExecution()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _sut.Execute();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.False(_sut.IsExecuting);
        _mockTargetProvider.Verify(provider => provider.GetTargets(), Times.Once);
        _mockUser.Verify(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), true), Times.Once);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
    }

    [Fact]
    public void Update_OnExecutionCompleteCooldownExecutionTimeElapsed_StartsCooldown()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnExecutionComplete };
        _sut.Execute();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.RemainingCooldown);
        Assert.Single(_events.OfType<AbilityCooldownStartedEvent>());
    }

    [Fact]
    public void Update_TargetLeftDuringExecutionTime_FailsWithInvalidTargetSelector()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.RequiresTarget).Returns(true);
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _targets.Add(CreateTarget(true).Object);
        _sut.Execute();
        _targets.Clear();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.InvalidTargetSelector, Assert.IsType<AbilityFailedEvent>(_events.Last()).StatusCode);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Update_TargetProviderStillNotReady_KeepsWaitingWithoutRepeatingEvent()
    {
        // Arrange
        _mockTargetProvider.Setup(provider => provider.IsReady).Returns(false);
        _sut.Execute();

        // Act
        _sut.Update(TimeSpan.FromSeconds(1));

        // Assert
        Assert.True(_sut.IsExecuting);
        Assert.Single(_events.OfType<AbilityAwaitingTargetsEvent>());
        _mockTargetProvider.Verify(provider => provider.GetTargets(), Times.Never);
    }

    [Fact]
    public void Update_TargetProviderBecomesReady_ResolvesTargetsOnceAndCompletesExecution()
    {
        // Arrange
        _mockTargetProvider.Setup(provider => provider.IsReady).Returns(false);
        _sut.Execute();
        _mockTargetProvider.Setup(provider => provider.IsReady).Returns(true);

        // Act
        _sut.Update(TimeSpan.FromSeconds(1));

        // Assert
        Assert.False(_sut.IsExecuting);
        _mockTargetProvider.Verify(provider => provider.GetTargets(), Times.Once);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
    }

    [Fact]
    public void Update_CancelledExecution_DoesNotApplyEffects()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _sut.Execute();
        _sut.CancelExecution();

        // Act
        _sut.Update(TimeSpan.FromSeconds(5));

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
        _mockTargetProvider.Verify(provider => provider.GetTargets(), Times.Never);
    }

    [Fact]
    public void Update_AutoApplyAbility_ExecutesAbility()
    {
        // Arrange
        _mockAbility.Setup(ability => ability.AllowAutoApply).Returns(true);

        // Act
        _sut.Update(TimeSpan.FromSeconds(1));

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
    }

    [Fact]
    public void Update_PassiveAutoApplyAbility_ExecutesAbility()
    {
        // Arrange
        _mockAbility.Setup(ability => ability.IsPassive).Returns(true);
        _mockAbility.Setup(ability => ability.AllowAutoApply).Returns(true);

        // Act
        _sut.Update(TimeSpan.FromSeconds(1));

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
    }

    [Fact]
    public void Update_AbilityWithoutAutoApply_DoesNotExecuteAbility()
    {
        // Arrange

        // Act
        _sut.Update(TimeSpan.FromSeconds(1));

        // Assert
        _mockUser.Verify(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), It.IsAny<bool>()), Times.Never);
        Assert.Empty(_events);
    }

    #endregion

    #region Helpers

    private static Mock<IAbilityTarget> CreateTarget(bool canTarget)
    {
        var mockTarget = new Mock<IAbilityTarget>();
        mockTarget.Setup(target => target.CanTarget).Returns(canTarget);

        return mockTarget;
    }

    private static Mock<IAbilityModifier> CreateCostModifier(double? chance, float cost)
    {
        var mockModifier = new Mock<IAbilityModifier>();
        mockModifier.Setup(modifier => modifier.Chance).Returns(chance);
        mockModifier.Setup(modifier => modifier.Modify(It.IsAny<IAbilityExecutionContext>()))
            .Callback<IAbilityExecutionContext>(context => context.AbilityDetails.RequiredProvisions = [new Provision(ManaId, cost)]);

        return mockModifier;
    }

    private static ProvisionExpenditureSummary CreateInsufficientSummary()
        => new([new ProvisionExpenseDetail(ManaId, 10, 0)]);

    #endregion
}
