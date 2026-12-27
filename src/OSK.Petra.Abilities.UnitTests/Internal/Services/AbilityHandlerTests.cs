using Moq;
using OSK.Petra.Abilities.Events;
using OSK.Petra.Abilities.Internal.Models;
using OSK.Petra.Abilities.Internal.Services;
using OSK.Petra.Abilities.Lifetimes;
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
    private readonly AbilitySystem _system;
    private readonly AbilityManager _manager;
    private readonly AbilityHandler _sut;

    #endregion

    #region Constructors

    public AbilityHandlerTests()
    {
        _mockProbabilityRoller = new Mock<IProbabilityRoller>();
        _mockServiceProvider = new Mock<IServiceProvider>();

        _mockEffect = CreateEffect(EffectTargeting.Optional);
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
        _mockUser.As<IAbilityTarget>();
        _mockUser.Setup(user => user.GetAbilityDetails()).Returns([]);
        _mockUser.Setup(user => user.GetAbilityModifiers()).Returns(() => _modifiers);
        _mockUser.Setup(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), It.IsAny<bool>()))
            .Returns(ProvisionExpenditureSummary.Empty);

        _system = new AbilitySystem(_mockProbabilityRoller.Object, _mockServiceProvider.Object);
        _manager = new AbilityManager(_mockUser.Object, _system, _mockProbabilityRoller.Object, _mockServiceProvider.Object);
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

    #region IsReady

    [Fact]
    public void IsReady_IdleAbility_ReturnsTrue()
    {
        // Arrange

        // Act
        var isReady = _sut.IsReady;

        // Assert
        Assert.True(isReady);
    }

    [Fact]
    public void IsReady_PassiveAbility_ReturnsFalse()
    {
        // Arrange
        _mockAbility.Setup(ability => ability.IsPassive).Returns(true);

        // Act
        var isReady = _sut.IsReady;

        // Assert
        Assert.False(isReady);
    }

    [Fact]
    public void IsReady_ExecutionInProgress_ReturnsFalse()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(3);
        _sut.Execute();

        // Act
        var isReady = _sut.IsReady;

        // Assert
        Assert.False(isReady);
    }

    [Fact]
    public void IsReady_CooldownRemaining_ReturnsFalse()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5) };
        _sut.Execute();

        // Act
        var isReady = _sut.IsReady;

        // Assert
        Assert.False(isReady);
    }

    [Fact]
    public void IsReady_CooldownElapsed_ReturnsTrue()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5) };
        _sut.Execute();
        _sut.Update(TimeSpan.FromSeconds(5));

        // Act
        var isReady = _sut.IsReady;

        // Assert
        Assert.True(isReady);
    }

    [Fact]
    public void IsReady_WaitingOnEffects_ReturnsFalse()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };
        _effectDetails.Lifetime = new Mock<IEffectLifetime>().Object;
        _sut.Execute();

        // Act
        var isReady = _sut.IsReady;

        // Assert
        Assert.False(isReady);
    }

    [Fact]
    public void IsReady_BlockedAbility_ReturnsFalse()
    {
        // Arrange
        ApplyBlockingEffect(ability => true);
        _sut.UpdateBlockers(raiseEvents: false);

        // Act
        var isReady = _sut.IsReady;

        // Assert
        Assert.False(isReady);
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
        Assert.Equal(TimeSpan.FromSeconds(2), execution.TimeRemaining);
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
        Assert.Equal(TimeSpan.Zero, execution.TimeRemaining);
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

    #region TargetProvider

    [Fact]
    public void TargetProvider_NotExecuting_ReturnsAbilityTargetProvider()
    {
        // Arrange

        // Act
        var targetProvider = _sut.TargetProvider;

        // Assert
        Assert.Same(_mockTargetProvider.Object, targetProvider);
    }

    [Fact]
    public void TargetProvider_AbilityWithoutTargetProvider_ReturnsNull()
    {
        // Arrange
        _sut.UpdateDetails(new AbilityDetails { Ability = _mockAbility.Object });

        // Act
        var targetProvider = _sut.TargetProvider;

        // Assert
        Assert.Null(targetProvider);
    }

    [Fact]
    public void TargetProvider_ExecutingWithProviderFromOptions_ReturnsProviderFromOptions()
    {
        // Arrange
        var mockOptionsProvider = new Mock<IAbilityTargetProvider>();
        _details.ExecutionTime = TimeSpan.FromSeconds(3);
        _sut.Execute(new AbilityExecutionOptions { TargetProvider = mockOptionsProvider.Object });

        // Act
        var targetProvider = _sut.TargetProvider;

        // Assert
        Assert.Same(mockOptionsProvider.Object, targetProvider);
    }

    [Fact]
    public void TargetProvider_ExecutionWithProviderFromOptionsEnded_ReturnsAbilityTargetProvider()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(3);
        _sut.Execute(new AbilityExecutionOptions { TargetProvider = new Mock<IAbilityTargetProvider>().Object });
        _sut.CancelExecution();

        // Act
        var targetProvider = _sut.TargetProvider;

        // Assert
        Assert.Same(_mockTargetProvider.Object, targetProvider);
    }

    #endregion

    #region ExecutionTimer

    [Fact]
    public void ExecutionTimer_NotExecuting_ReturnsNull()
    {
        // Arrange

        // Act
        var timer = _sut.ExecutionTimer;

        // Assert
        Assert.Null(timer);
    }

    [Fact]
    public void ExecutionTimer_ExecutionTimePartlyElapsed_ReturnsRemainingTime()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(3);
        _sut.Execute();
        _sut.Update(TimeSpan.FromSeconds(1));

        // Act
        var timer = _sut.ExecutionTimer;

        // Assert
        Assert.Equal(new TimerState(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(2)), timer);
    }

    [Fact]
    public void ExecutionTimer_AwaitingTargets_ReturnsNull()
    {
        // Arrange
        _mockTargetProvider.Setup(provider => provider.IsReady).Returns(false);
        _sut.Execute();

        // Act
        var timer = _sut.ExecutionTimer;

        // Assert
        Assert.Null(timer);
        Assert.True(_sut.IsExecuting);
    }

    #endregion

    #region ActiveTimer

    [Fact]
    public void ActiveTimer_WaitingOnTimedEffects_ReturnsLongestTimer()
    {
        // Arrange
        SetOnEffectEndCooldown();
        _effectDetails.Lifetime = new DurationLifetime(TimeSpan.FromSeconds(3));
        _details.Effects.Add(CreateLastingEffect(new DurationLifetime(TimeSpan.FromSeconds(6))));
        _sut.Execute();
        _system.Update(TimeSpan.FromSeconds(1));

        // Act
        var timer = _sut.ActiveTimer;

        // Assert
        Assert.Equal(new TimerState(TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(5)), timer);
    }

    [Fact]
    public void ActiveTimer_WaitingOnTimedAndPermanentEffects_ReturnsNull()
    {
        // Arrange
        SetOnEffectEndCooldown();
        _effectDetails.Lifetime = new DurationLifetime(TimeSpan.FromSeconds(3));
        _details.Effects.Add(CreateLastingEffect(new PermanentLifetime()));
        _sut.Execute();

        // Act
        var timer = _sut.ActiveTimer;

        // Assert
        Assert.Null(timer);
        Assert.True(_sut.WaitingOnEffects);
    }

    [Fact]
    public void ActiveTimer_ActiveEffectNotWaitedOn_ReturnsNull()
    {
        // Arrange
        _effectDetails.Lifetime = new DurationLifetime(TimeSpan.FromSeconds(3));
        _sut.Execute();

        // Act
        var timer = _sut.ActiveTimer;

        // Assert
        Assert.Null(timer);
        Assert.Single(_sut.ActiveEffects);
    }

    #endregion

    #region CooldownTimer

    [Fact]
    public void CooldownTimer_NotOnCooldown_ReturnsNull()
    {
        // Arrange

        // Act
        var timer = _sut.CooldownTimer;

        // Assert
        Assert.Null(timer);
    }

    [Fact]
    public void CooldownTimer_CooldownPartlyElapsed_ReturnsRemainingTime()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5) };
        _sut.Execute();
        _sut.Update(TimeSpan.FromSeconds(2));

        // Act
        var timer = _sut.CooldownTimer;

        // Assert
        Assert.Equal(new TimerState(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(3)), timer);
    }

    #endregion

    #region ActiveEffects

    [Fact]
    public void ActiveEffects_LastingEffectWithoutOnEffectEndCooldown_ReturnsEffectWithoutWaitingOnIt()
    {
        // Arrange
        _effectDetails.Lifetime = new PermanentLifetime();
        _sut.Execute();

        // Act
        var activeEffects = _sut.ActiveEffects;

        // Assert
        Assert.Same(_mockEffect.Object, Assert.Single(activeEffects).Effect);
        Assert.False(_sut.WaitingOnEffects);
    }

    [Fact]
    public void ActiveEffects_EffectEnded_ReturnsEmpty()
    {
        // Arrange
        _effectDetails.Lifetime = new DurationLifetime(TimeSpan.FromSeconds(3));
        _sut.Execute();
        _system.Update(TimeSpan.FromSeconds(3));

        // Act
        var activeEffects = _sut.ActiveEffects;

        // Assert
        Assert.Empty(activeEffects);
    }

    [Fact]
    public void ActiveEffects_EffectTerminatedByAbilityEventSubscriber_ReturnsEmpty()
    {
        // Arrange
        var effectManager = _system.AddTarget(_mockUser.Object);
        _manager.AbilityEvent += abilityEvent =>
        {
            if (abilityEvent is AbilityEffectAppliedEvent)
            {
                effectManager.Terminate(_mockEffect.Object.Id);
            }
        };
        SetOnEffectEndCooldown();
        _effectDetails.Lifetime = new PermanentLifetime();
        _sut.Execute();

        // Act
        var activeEffects = _sut.ActiveEffects;

        // Assert
        Assert.Empty(activeEffects);
        Assert.False(_sut.WaitingOnEffects);
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
    }

    [Fact]
    public void ActiveEffects_EffectTerminatedByEffectEventSubscriber_ReturnsEmpty()
    {
        // Arrange
        var effectManager = _system.AddTarget(_mockUser.Object);
        effectManager.EffectEvent += effectEvent =>
        {
            if (effectEvent is AbilityEffectAppliedEvent)
            {
                effectManager.Terminate(_mockEffect.Object.Id);
            }
        };
        SetOnEffectEndCooldown();
        _effectDetails.Lifetime = new PermanentLifetime();
        _sut.Execute();

        // Act
        var activeEffects = _sut.ActiveEffects;

        // Assert
        Assert.Empty(activeEffects);
        Assert.False(_sut.WaitingOnEffects);
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
    }

    #endregion

    #region WaitingOnEffects

    [Fact]
    public void WaitingOnEffects_OnEffectEndCooldownWithActiveEffect_ReturnsTrue()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };
        _effectDetails.Lifetime = new Mock<IEffectLifetime>().Object;
        _sut.Execute();

        // Act
        var waitingOnEffects = _sut.WaitingOnEffects;

        // Assert
        Assert.True(waitingOnEffects);
    }

    [Fact]
    public void WaitingOnEffects_ActiveEffectEnded_ReturnsFalse()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };
        _effectDetails.Lifetime = new Mock<IEffectLifetime>().Object;
        _sut.Execute();
        Assert.Single(_system.AddTarget(_mockUser.Object).Handlers).Terminate();

        // Act
        var waitingOnEffects = _sut.WaitingOnEffects;

        // Assert
        Assert.False(waitingOnEffects);
    }

    [Fact]
    public void WaitingOnEffects_OnExecutionStartCooldownWithActiveEffect_ReturnsFalse()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnExecutionStart };
        _effectDetails.Lifetime = new Mock<IEffectLifetime>().Object;
        _sut.Execute();

        // Act
        var waitingOnEffects = _sut.WaitingOnEffects;

        // Assert
        Assert.False(waitingOnEffects);
        Assert.Single(_system.AddTarget(_mockUser.Object).Handlers);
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
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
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
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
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
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
        _targets.AddRange([CreateTarget(true).Object, CreateTarget(true).Object]);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Exactly(2));
        Assert.Equal(2, _events.OfType<AbilityAppliedEvent>().Count());
    }

    [Fact]
    public void Execute_ExecutionTimeSet_IsExecutingWhenStartedEventIsRaised()
    {
        // Arrange
        var executionTime = TimeSpan.FromSeconds(2);
        _details.ExecutionTime = executionTime;
        TimerState? timer = null;
        OnExecutionStarted(() => timer = _sut.ExecutionTimer);

        // Act
        _sut.Execute();

        // Assert
        Assert.Equal(new TimerState(executionTime, executionTime), timer);
    }

    [Fact]
    public void Execute_CancelledByStartedEventSubscriber_ReturnsCancelledWithoutApplyingEffects()
    {
        // Arrange
        OnExecutionStarted(_sut.CancelExecution);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Cancelled, result.Status);
        Assert.False(_sut.IsExecuting);
        Assert.Single(_events.OfType<AbilityExecutionCancelledEvent>());
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Execute_CancelledByStartedEventSubscriber_KeepsExecutionStartCooldown()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnExecutionStart };
        OnExecutionStarted(_sut.CancelExecution);

        // Act
        _sut.Execute();

        // Assert
        Assert.NotNull(_sut.CooldownTimer);
    }

    [Fact]
    public void Execute_RemovedByStartedEventSubscriber_ReturnsCancelledWithoutStartingCooldown()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnExecutionStart };
        OnExecutionStarted(() => _sut.Remove(raiseEvents: false));

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Cancelled, result.Status);
        Assert.Null(_sut.CooldownTimer);
    }

    [Fact]
    public void Execute_OptionalEffectWithoutTargets_AppliesEffectWithoutTarget()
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
    public void Execute_OptionalEffectWithMultipleTargets_AppliesEffectToEachTargetOnly()
    {
        // Arrange
        _targets.AddRange([CreateTarget(true).Object, CreateTarget(true).Object]);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target != null)), Times.Exactly(2));
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Exactly(2));
    }

    [Fact]
    public void Execute_OptionalEffectAcceptsNoTargets_AppliesEffectOnceWithoutTarget()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.CanApplyTo(It.IsAny<IAbilityUser>(), It.IsAny<IAbilityTarget>())).Returns(false);
        _targets.AddRange([CreateTarget(true).Object, CreateTarget(true).Object]);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target == null)), Times.Once);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
        Assert.Null(Assert.Single(_events.OfType<AbilityAppliedEvent>()).Target);
    }

    [Fact]
    public void Execute_RequiredAndUserEffectsWithMultipleTargets_AppliesUserEffectOnceToUser()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.User);
        var mockRequiredEffect = CreateEffect(EffectTargeting.Required);
        _details.Effects.Add(new EffectDetails { Effect = mockRequiredEffect.Object });
        _targets.AddRange([CreateTarget(true).Object, CreateTarget(true).Object]);

        // Act
        _sut.Execute();

        // Assert
        mockRequiredEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target != _mockUser.Object)), Times.Exactly(2));
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context =>
            context.Target == _mockUser.Object && context.Owner == _mockUser.Object)), Times.Once);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
    }

    [Fact]
    public void Execute_UserEffectAndUserIsNotTarget_AppliesEffectToUserWithoutTarget()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.User);
        var mockUser = new Mock<IAbilityUser>();
        mockUser.Setup(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), It.IsAny<bool>()))
            .Returns(ProvisionExpenditureSummary.Empty);
        var manager = new AbilityManager(mockUser.Object, _system, _mockProbabilityRoller.Object, _mockServiceProvider.Object);
        var handler = new AbilityHandler(manager, _details, _mockProbabilityRoller.Object, _mockServiceProvider.Object);

        // Act
        handler.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.Is<IEffectContext>(context =>
            context.Target == null && context.Owner == mockUser.Object)), Times.Once);
    }

    [Fact]
    public void Execute_EffectsAcceptDifferentTargets_AppliesEachEffectToItsAcceptedTargetsOnly()
    {
        // Arrange
        var enemy = CreateTarget(true).Object;
        var ally = CreateTarget(true).Object;
        _targets.AddRange([enemy, ally, CreateTarget(true).Object]);
        var mockDamage = CreateEffect(EffectTargeting.Required, enemy);
        var mockHeal = CreateEffect(EffectTargeting.Required, ally);
        _details.Effects = [new EffectDetails { Effect = mockDamage.Object }, new EffectDetails { Effect = mockHeal.Object }];

        // Act
        _sut.Execute();

        // Assert
        mockDamage.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target == enemy)), Times.Once);
        mockDamage.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
        mockHeal.Verify(effect => effect.Apply(It.Is<IEffectContext>(context => context.Target == ally)), Times.Once);
        mockHeal.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
        Assert.Equal([enemy, ally], _events.OfType<AbilityAppliedEvent>().Select(abilityEvent => abilityEvent.Target));
    }

    [Fact]
    public void Execute_OneRequiredEffectAcceptsNoTargets_AppliesOtherEffect()
    {
        // Arrange
        var enemy = CreateTarget(true).Object;
        _targets.Add(enemy);
        var mockDamage = CreateEffect(EffectTargeting.Required, enemy);
        var mockHeal = CreateEffect(EffectTargeting.Required, CreateTarget(true).Object);
        _details.Effects = [new EffectDetails { Effect = mockDamage.Object }, new EffectDetails { Effect = mockHeal.Object }];

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Applied, result.Status);
        mockDamage.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
        mockHeal.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Execute_RequiredEffectsAcceptNoTargets_FailsWithInvalidTargetSelector()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
        _mockEffect.Setup(effect => effect.CanApplyTo(It.IsAny<IAbilityUser>(), It.IsAny<IAbilityTarget>())).Returns(false);
        _targets.Add(CreateTarget(true).Object);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.InvalidTargetSelector, result.Status);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Execute_NoEffectsWithTarget_RaisesAppliedEventForTarget()
    {
        // Arrange
        _details.Effects = [];
        var target = CreateTarget(true).Object;
        _targets.Add(target);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Applied, result.Status);
        Assert.Same(target, Assert.Single(_events.OfType<AbilityAppliedEvent>()).Target);
    }

    [Fact]
    public void Execute_ValidTarget_SpendsProvisionsAppliesEffectAndRaisesEventsInOrder()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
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
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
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
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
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
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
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
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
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
        Assert.Null(_sut.CooldownTimer);
        Assert.Empty(_events.OfType<AbilityCooldownStartedEvent>());
    }

    [Fact]
    public void Execute_OnEffectEndCooldownWithInstantEffect_StartsCooldownOnCompletion()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Applied, result.Status);
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
        Assert.Single(_events.OfType<AbilityCooldownStartedEvent>());
    }

    [Fact]
    public void Execute_OnEffectEndCooldownWithLastingEffect_DoesNotStartCooldown()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };
        _effectDetails.Lifetime = new Mock<IEffectLifetime>().Object;

        // Act
        _sut.Execute();

        // Assert
        Assert.Null(_sut.CooldownTimer);
        Assert.Empty(_events.OfType<AbilityCooldownStartedEvent>());
    }

    [Fact]
    public void Execute_EffectsFromLastExecutionStillActive_ReturnsWaitingOnActiveEffects()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };
        _effectDetails.Lifetime = new Mock<IEffectLifetime>().Object;
        _sut.Execute();

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.WaitingOnActiveEffects, result.Status);
    }

    [Fact]
    public void Execute_OnEffectEndCooldownChanceRollFails_StartsCooldown()
    {
        // Arrange
        _details.Chance = 0;
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };
        _effectDetails.Lifetime = new Mock<IEffectLifetime>().Object;

        // Act
        _sut.Execute();

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
    }

    [Fact]
    public void Execute_InstantEffect_AppliesAndRemovesEffectWithoutTrackingIt()
    {
        // Arrange

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
        _mockEffect.Verify(effect => effect.Remove(It.IsAny<IEffectContext>()), Times.Once);
        Assert.Empty(_system.AddTarget(_mockUser.Object).Handlers);
    }

    [Fact]
    public void Execute_LastingTargetedEffect_TracksEffectOnTarget()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
        _effectDetails.Lifetime = new Mock<IEffectLifetime>().Object;
        var target = CreateTarget(true).Object;
        _targets.Add(target);

        // Act
        _sut.Execute();

        // Assert
        var effectHandler = Assert.Single(_system.AddTarget(target).Handlers);
        Assert.Same(_mockEffect.Object, effectHandler.Effect);
        Assert.Same(target, effectHandler.Target);
        _mockEffect.Verify(effect => effect.Remove(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Execute_LastingTargetlessEffect_TracksEffectOnUser()
    {
        // Arrange
        _effectDetails.Lifetime = new Mock<IEffectLifetime>().Object;

        // Act
        _sut.Execute();

        // Assert
        var effectHandler = Assert.Single(_system.AddTarget(_mockUser.Object).Handlers);
        Assert.Same(_mockUser.Object, effectHandler.Owner);
        Assert.Null(effectHandler.Target);
    }

    [Fact]
    public void Execute_UserEffectModifier_ModifiesEffectDetailsBeforeChanceRoll()
    {
        // Arrange
        _mockUser.Setup(user => user.GetEffectModifiers()).Returns([CreateEffectChanceModifier(0).Object]);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
        Assert.Equal(AbilityExecutionStatusCode.ChanceFailed, Assert.IsType<AbilityEffectFailedEvent>(_events.Last()).StatusCode);
    }

    [Fact]
    public void Execute_TargetEffectModifier_RunsAfterUserModifier()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
        _mockUser.Setup(user => user.GetEffectModifiers()).Returns([CreateEffectChanceModifier(0).Object]);
        var mockTarget = CreateTarget(true);
        mockTarget.Setup(target => target.GetEffectModifiers()).Returns([CreateEffectChanceModifier(1).Object]);
        _targets.Add(mockTarget.Object);

        // Act
        _sut.Execute();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Once);
    }

    [Fact]
    public void Execute_EffectModifier_LeavesBaseEffectDetailsUnchanged()
    {
        // Arrange
        _mockUser.Setup(user => user.GetEffectModifiers()).Returns([CreateEffectChanceModifier(0).Object]);

        // Act
        _sut.Execute();

        // Assert
        Assert.Null(_effectDetails.Chance);
    }

    [Fact]
    public void Execute_BlockedAbility_ReturnsBlockedWithBlockers()
    {
        // Arrange
        var blockingEffect = ApplyBlockingEffect(ability => true);
        _sut.UpdateBlockers(raiseEvents: false);

        // Act
        var result = _sut.Execute();

        // Assert
        Assert.Equal(AbilityExecutionStatusCode.Blocked, result.Status);
        Assert.Same(blockingEffect, Assert.Single(result.BlockingEffects).Effect);
        _mockUser.Verify(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), It.IsAny<bool>()), Times.Never);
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
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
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
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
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
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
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
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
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

    #region UpdateBlockers

    [Fact]
    public void UpdateBlockers_BlockingEffectAdded_RaisesBlockedEvent()
    {
        // Arrange
        var blockingEffect = ApplyBlockingEffect(ability => true);

        // Act
        _sut.UpdateBlockers(raiseEvents: true);

        // Assert
        var blockedEvent = Assert.IsType<AbilityBlockedEvent>(_events.Last());
        Assert.Same(blockingEffect, Assert.Single(blockedEvent.Blockers).Effect);
        Assert.Same(blockingEffect, Assert.Single(_sut.Blockers).Effect);
    }

    [Fact]
    public void UpdateBlockers_BlockDoesNotMatchAbility_LeavesAbilityUnblocked()
    {
        // Arrange
        ApplyBlockingEffect(ability => false);

        // Act
        _sut.UpdateBlockers(raiseEvents: true);

        // Assert
        Assert.Empty(_sut.Blockers);
        Assert.Empty(_events.OfType<AbilityBlockedEvent>());
    }

    [Fact]
    public void UpdateBlockers_InterruptibleExecution_CancelsExecution()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _sut.Execute();
        ApplyBlockingEffect(ability => true);

        // Act
        _sut.UpdateBlockers(raiseEvents: true);

        // Assert
        Assert.False(_sut.IsExecuting);
        Assert.IsType<AbilityExecutionCancelledEvent>(_events.Last());
    }

    [Fact]
    public void UpdateBlockers_UninterruptibleExecution_KeepsExecuting()
    {
        // Arrange
        _details.ExecutionTime = TimeSpan.FromSeconds(2);
        _details.IsInterruptible = false;
        _sut.Execute();
        ApplyBlockingEffect(ability => true);

        // Act
        _sut.UpdateBlockers(raiseEvents: true);

        // Assert
        Assert.True(_sut.IsExecuting);
        Assert.DoesNotContain(_events, abilityEvent => abilityEvent is AbilityExecutionCancelledEvent);
    }

    [Fact]
    public void UpdateBlockers_BlockingEffectEnded_RaisesUnblockedEvent()
    {
        // Arrange
        var blockingEffect = ApplyBlockingEffect(ability => true);
        _sut.UpdateBlockers(raiseEvents: true);
        blockingEffect.Terminate();

        // Act
        _sut.UpdateBlockers(raiseEvents: true);

        // Assert
        Assert.Empty(_sut.Blockers);
        Assert.IsType<AbilityUnblockedEvent>(_events.Last());
    }

    [Fact]
    public void UpdateBlockers_EventsNotRaised_SetsBlockersWithoutEvents()
    {
        // Arrange
        ApplyBlockingEffect(ability => true);

        // Act
        _sut.UpdateBlockers(raiseEvents: false);

        // Assert
        Assert.Single(_sut.Blockers);
        Assert.Empty(_events);
    }

    #endregion

    #region Update

    [Fact]
    public void Update_LastingEffectExpires_StartsOnEffectEndCooldown()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };
        var mockLifetime = new Mock<IEffectLifetime>();
        mockLifetime.Setup(lifetime => lifetime.IsComplete(It.IsAny<IEffectContext>()))
            .Returns<IEffectContext>(context => context.Runtime >= TimeSpan.FromSeconds(3));
        _effectDetails.Lifetime = mockLifetime.Object;
        _sut.Execute();

        // Act
        _system.Update(TimeSpan.FromSeconds(3));

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
        Assert.Single(_events.OfType<AbilityCooldownStartedEvent>());
    }

    [Fact]
    public void Update_BlockedAutoApplyAbility_DoesNotExecuteAbility()
    {
        // Arrange
        _mockAbility.Setup(ability => ability.AllowAutoApply).Returns(true);
        ApplyBlockingEffect(ability => true);
        _sut.UpdateBlockers(raiseEvents: false);

        // Act
        _sut.Update(TimeSpan.FromSeconds(1));

        // Assert
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Update_CooldownRemaining_ReducesCooldown()
    {
        // Arrange
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5) };
        _sut.Execute();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(3), _sut.CooldownTimer?.TimeRemaining);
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
        Assert.Null(_sut.CooldownTimer);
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
        Assert.Equal(TimeSpan.FromSeconds(5), _sut.CooldownTimer?.TimeRemaining);
        Assert.Single(_events.OfType<AbilityCooldownStartedEvent>());
    }

    [Fact]
    public void Update_TargetLeftDuringExecutionTime_FailsWithInvalidTargetSelector()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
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

    private void OnExecutionStarted(Action action)
    {
        _manager.AbilityEvent += abilityEvent =>
        {
            if (abilityEvent is AbilityExecutionStartedEvent)
            {
                action();
            }
        };
    }

    private void SetOnEffectEndCooldown()
    {
        _details.Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5), CooldownStartPhase = CooldownStartPhase.OnEffectEnd };
    }

    private static EffectDetails CreateLastingEffect(IEffectLifetime lifetime)
    {
        var mockEffect = CreateEffect(EffectTargeting.Optional);
        mockEffect.Setup(effect => effect.Id).Returns(Guid.NewGuid());

        return new EffectDetails { Effect = mockEffect.Object, Lifetime = lifetime };
    }

    // Mocks don't run the interface's default CanApplyTo. Without accepted targets, the effect accepts every target
    private static Mock<IEffect> CreateEffect(EffectTargeting targeting, params IAbilityTarget[] acceptedTargets)
    {
        var mockEffect = new Mock<IEffect>();
        mockEffect.Setup(effect => effect.Targeting).Returns(targeting);
        mockEffect.Setup(effect => effect.CanApplyTo(It.IsAny<IAbilityUser>(), It.IsAny<IAbilityTarget>()))
            .Returns<IAbilityUser, IAbilityTarget>((_, target) => acceptedTargets.Length is 0 || acceptedTargets.Contains(target));

        return mockEffect;
    }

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

    private static Mock<IEffectModifier> CreateEffectChanceModifier(double chance)
    {
        var mockModifier = new Mock<IEffectModifier>();
        mockModifier.Setup(modifier => modifier.Modify(It.IsAny<IEffectExecutionContext>()))
            .Callback<IEffectExecutionContext>(context => context.EffectDetails.Chance = chance);

        return mockModifier;
    }

    // Puts a lasting effect on the user that blocks the abilities matching the predicate
    private IEffectHandler ApplyBlockingEffect(Func<IAbility, bool> predicate)
    {
        var mockBlockingEffect = new Mock<IEffect>();
        mockBlockingEffect.Setup(effect => effect.Id).Returns(Guid.NewGuid());
        mockBlockingEffect.Setup(effect => effect.Apply(It.IsAny<IEffectContext>()))
            .Callback<IEffectContext>(context => context.BlockAbilities(predicate));
        var effectDetails = new EffectDetails { Effect = mockBlockingEffect.Object, Lifetime = new Mock<IEffectLifetime>().Object };

        return _system.ApplyEffect(new EffectExecutionContext(_mockServiceProvider.Object, _mockUser.Object, _mockAbility.Object,
            _mockUser.Object, null, effectDetails))!;
    }

    #endregion
}
