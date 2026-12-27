using Moq;
using OSK.Petra.Abilities.Events;
using OSK.Petra.Abilities.Internal.Models;
using OSK.Petra.Abilities.Internal.Services;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Probabilities.Ports;
using OSK.Petra.Provisions.Models;

namespace OSK.Petra.Abilities.UnitTests.Internal.Services;

public class AbilityManagerTests
{
    #region Variables

    private readonly Mock<IProbabilityRoller> _mockProbabilityRoller;
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly Mock<IAbilityUser> _mockUser;
    private readonly Mock<IAbility> _mockAbility;
    private readonly List<AbilityDetails> _abilities;
    private readonly List<AbilityUserEvent> _events = [];
    private readonly AbilitySystem _system;
    private readonly AbilityManager _sut;

    #endregion

    #region Constructors

    public AbilityManagerTests()
    {
        _mockProbabilityRoller = new Mock<IProbabilityRoller>();
        _mockServiceProvider = new Mock<IServiceProvider>();

        _mockAbility = CreateAbility();
        _abilities = [new AbilityDetails { Ability = _mockAbility.Object }];

        _mockUser = new Mock<IAbilityUser>();
        _mockUser.Setup(user => user.GetAbilityDetails()).Returns(() => _abilities);
        _mockUser.Setup(user => user.GetAbilityModifiers()).Returns([]);
        _mockUser.Setup(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), It.IsAny<bool>()))
            .Returns(ProvisionExpenditureSummary.Empty);

        _system = new AbilitySystem(_mockProbabilityRoller.Object, _mockServiceProvider.Object);
        _sut = new AbilityManager(_mockUser.Object, _system, _mockProbabilityRoller.Object, _mockServiceProvider.Object);
        _sut.AbilityEvent += abilityEvent => _events.Add(abilityEvent);
    }

    #endregion

    #region TryGetHandler

    [Fact]
    public void TryGetHandler_KnownAbilityId_ReturnsTrueAndHandler()
    {
        // Arrange

        // Act
        var found = _sut.TryGetHandler(_mockAbility.Object.Id, out var handler);

        // Assert
        Assert.True(found);
        Assert.NotNull(handler);
        Assert.Same(_mockAbility.Object, handler.Ability);
    }

    [Fact]
    public void TryGetHandler_UnknownAbilityId_ReturnsFalseAndNull()
    {
        // Arrange

        // Act
        var found = _sut.TryGetHandler(Guid.NewGuid(), out var handler);

        // Assert
        Assert.False(found);
        Assert.Null(handler);
    }

    #endregion

    #region Refresh

    [Fact]
    public void Refresh_DisposedManager_ThrowsObjectDisposedException()
    {
        // Arrange
        _sut.Dispose();

        // Act
        var act = () => _sut.Refresh();

        // Assert
        Assert.Throws<ObjectDisposedException>(act);
    }

    [Fact]
    public void Refresh_AbilityDetailsWithoutAbility_ThrowsInvalidOperationException()
    {
        // Arrange
        _abilities.Add(new AbilityDetails { Ability = null! });

        // Act
        var act = () => _sut.Refresh();

        // Assert
        Assert.Throws<InvalidOperationException>(act);
    }

    [Fact]
    public void Refresh_TargetedEffectWithoutTargetProvider_ThrowsInvalidOperationException()
    {
        // Arrange
        var mockEffect = new Mock<IEffect>();
        mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
        _abilities.Add(new AbilityDetails
        {
            Ability = CreateAbility().Object,
            Effects = [new EffectDetails { Effect = mockEffect.Object }]
        });

        // Act
        var act = () => _sut.Refresh();

        // Assert
        Assert.Throws<InvalidOperationException>(act);
    }

    [Fact]
    public void Refresh_EffectDetailsWithoutEffect_ThrowsInvalidOperationException()
    {
        // Arrange
        _abilities.Add(new AbilityDetails
        {
            Ability = CreateAbility().Object,
            Effects = [new EffectDetails { Effect = null! }]
        });

        // Act
        var act = () => _sut.Refresh();

        // Assert
        Assert.Throws<InvalidOperationException>(act);
    }

    [Fact]
    public void Refresh_AbilityAdded_AddsHandlerAndRaisesRefreshedEvent()
    {
        // Arrange
        var addedAbility = CreateAbility();
        _abilities.Add(new AbilityDetails { Ability = addedAbility.Object });

        // Act
        _sut.Refresh();

        // Assert
        Assert.True(_sut.TryGetHandler(addedAbility.Object.Id, out _));
        var refreshedEvent = Assert.IsType<AbilitiesRefreshedEvent>(_events.Last());
        Assert.Same(addedAbility.Object, Assert.Single(refreshedEvent.AddedAbilities));
        Assert.Empty(refreshedEvent.RemovedAbilities);
    }

    [Fact]
    public void Refresh_AbilityRemoved_RemovesHandlerAndMakesItUnavailable()
    {
        // Arrange
        _sut.TryGetHandler(_mockAbility.Object.Id, out var handler);
        _abilities.Clear();

        // Act
        _sut.Refresh();

        // Assert
        Assert.Empty(_sut.Handlers);
        Assert.True(handler!.IsDisabled);
        Assert.Equal(AbilityExecutionStatusCode.AbilityUnavailable, handler.Execute().Status);
        var refreshedEvent = Assert.IsType<AbilitiesRefreshedEvent>(_events.Last());
        Assert.Same(_mockAbility.Object, Assert.Single(refreshedEvent.RemovedAbilities));
        Assert.Empty(refreshedEvent.AddedAbilities);
    }

    [Fact]
    public void Refresh_ExecutingAbilityRemoved_RaisesCancelledEvent()
    {
        // Arrange
        _abilities[0].ExecutionTime = TimeSpan.FromSeconds(2);
        _sut.TryGetHandler(_mockAbility.Object.Id, out var handler);
        handler!.Execute();
        _abilities.Clear();

        // Act
        _sut.Refresh();

        // Assert
        Assert.Contains(_events, abilityEvent => abilityEvent is AbilityExecutionCancelledEvent);
        Assert.False(handler.IsExecuting);
    }

    [Fact]
    public void Refresh_AbilityKept_KeepsHandlerStateAndReportsNoChanges()
    {
        // Arrange
        _abilities[0].Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(5) };
        _sut.TryGetHandler(_mockAbility.Object.Id, out var handler);
        handler!.Execute();
        _abilities[0] = new AbilityDetails { Ability = _mockAbility.Object };

        // Act
        _sut.Refresh();

        // Assert
        _sut.TryGetHandler(_mockAbility.Object.Id, out var refreshedHandler);
        Assert.Same(handler, refreshedHandler);
        Assert.Equal(TimeSpan.FromSeconds(5), refreshedHandler!.CooldownTimer?.TimeRemaining);
        var refreshedEvent = Assert.IsType<AbilitiesRefreshedEvent>(_events.Last());
        Assert.Empty(refreshedEvent.AddedAbilities);
        Assert.Empty(refreshedEvent.RemovedAbilities);
    }

    #endregion

    #region RefreshBlockers

    [Fact]
    public void RefreshBlockers_BlockingEffectOnUser_BlocksHandlersAndRaisesBlockedEvent()
    {
        // Arrange
        var mockEffect = new Mock<IEffect>();
        mockEffect.Setup(effect => effect.Apply(It.IsAny<IEffectContext>()))
            .Callback<IEffectContext>(context => context.BlockAbilities(ability => true));
        var effectDetails = new EffectDetails { Effect = mockEffect.Object, Lifetime = new Mock<IEffectLifetime>().Object };
        _system.ApplyEffect(new EffectExecutionContext(_mockServiceProvider.Object, _mockUser.Object, _mockAbility.Object,
            _mockUser.Object, null, effectDetails));

        // Act
        _sut.RefreshBlockers();

        // Assert
        Assert.Single(Assert.Single(_sut.Handlers).Blockers);
        Assert.IsType<AbilityBlockedEvent>(_events.Last());
    }

    #endregion

    #region Dispose

    [Fact]
    public void Dispose_ActiveManager_RemovesManagerFromSystem()
    {
        // Arrange
        var manager = _system.AddUser(_mockUser.Object);

        // Act
        manager.Dispose();

        // Assert
        Assert.NotSame(manager, _system.AddUser(_mockUser.Object));
    }

    [Fact]
    public void Dispose_ExecutingAbility_ClearsHandlersWithoutRaisingEvents()
    {
        // Arrange
        _abilities[0].ExecutionTime = TimeSpan.FromSeconds(2);
        _sut.TryGetHandler(_mockAbility.Object.Id, out var handler);
        handler!.Execute();
        _events.Clear();

        // Act
        _sut.Dispose();

        // Assert
        Assert.Empty(_sut.Handlers);
        Assert.Empty(_events);
        Assert.False(handler.IsExecuting);
        Assert.Equal(AbilityExecutionStatusCode.AbilityUnavailable, handler.Execute().Status);
    }

    #endregion

    #region Helpers

    private static Mock<IAbility> CreateAbility()
    {
        var mockAbility = new Mock<IAbility>();
        mockAbility.Setup(ability => ability.Id).Returns(Guid.NewGuid());

        return mockAbility;
    }

    #endregion
}
