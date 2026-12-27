using Moq;
using OSK.Petra.Abilities.Events;
using OSK.Petra.Abilities.Internal.Models;
using OSK.Petra.Abilities.Internal.Services;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Probabilities.Ports;

namespace OSK.Petra.Abilities.UnitTests.Internal.Services;

public class EffectManagerTests
{
    #region Variables

    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly Mock<IAbilityTarget> _mockParticipant;
    private readonly Mock<IAbilityUser> _mockUser;
    private readonly Mock<IAbility> _mockAbility;
    private readonly Mock<IEffect> _mockEffect;
    private readonly AbilitySystem _system;
    private readonly List<AbilityEffectEvent> _events = [];
    private readonly EffectManager _sut;

    #endregion

    #region Constructors

    public EffectManagerTests()
    {
        _mockServiceProvider = new Mock<IServiceProvider>();
        // The participant is a user as well, so blocks on it can reach its abilities
        _mockParticipant = new Mock<IAbilityTarget>();
        _mockUser = _mockParticipant.As<IAbilityUser>();
        _mockAbility = new Mock<IAbility>();

        _mockEffect = new Mock<IEffect>();
        _mockEffect.Setup(effect => effect.Id).Returns(Guid.NewGuid());

        _system = new AbilitySystem(new Mock<IProbabilityRoller>().Object, _mockServiceProvider.Object);
        _sut = (EffectManager)_system.AddTarget(_mockParticipant.Object);
        _sut.EffectEvent += effectEvent => _events.Add(effectEvent);
    }

    #endregion

    #region TryGetHandler

    [Fact]
    public void TryGetHandler_ActiveEffectId_ReturnsTrueAndHandler()
    {
        // Arrange
        var effectHandler = ApplyLastingEffect();

        // Act
        var found = _sut.TryGetHandler(_mockEffect.Object.Id, out var handler);

        // Assert
        Assert.True(found);
        Assert.Same(effectHandler, handler);
    }

    [Fact]
    public void TryGetHandler_UnknownEffectId_ReturnsFalseAndNull()
    {
        // Arrange

        // Act
        var found = _sut.TryGetHandler(Guid.NewGuid(), out var handler);

        // Assert
        Assert.False(found);
        Assert.Null(handler);
    }

    #endregion

    #region Terminate

    [Fact]
    public void Terminate_ActiveEffectId_TerminatesEffectAndReturnsTrue()
    {
        // Arrange
        ApplyLastingEffect();

        // Act
        var terminated = _sut.Terminate(_mockEffect.Object.Id);

        // Assert
        Assert.True(terminated);
        Assert.Empty(_sut.Handlers);
        Assert.IsType<AbilityEffectTerminatedEvent>(_events.Last());
    }

    [Fact]
    public void Terminate_UnknownEffectId_ReturnsFalse()
    {
        // Arrange
        ApplyLastingEffect();

        // Act
        var terminated = _sut.Terminate(Guid.NewGuid());

        // Assert
        Assert.False(terminated);
        Assert.Single(_sut.Handlers);
    }

    #endregion

    #region Dispose

    [Fact]
    public void Dispose_ActiveEffects_RemovesEffectsWithoutRaisingEvents()
    {
        // Arrange
        ApplyLastingEffect();
        _events.Clear();

        // Act
        _sut.Dispose();

        // Assert
        Assert.Empty(_sut.Handlers);
        Assert.Empty(_events);
        _mockEffect.Verify(effect => effect.Remove(It.IsAny<IEffectContext>()), Times.Once);
    }

    [Fact]
    public void Dispose_ActiveManager_RemovesManagerFromSystem()
    {
        // Arrange

        // Act
        _sut.Dispose();

        // Assert
        Assert.NotSame(_sut, _system.AddTarget(_mockParticipant.Object));
    }

    [Fact]
    public void Dispose_BlockingEffectOnUser_UnblocksUserAbilities()
    {
        // Arrange
        _mockUser.Setup(user => user.GetAbilityDetails()).Returns([new AbilityDetails { Ability = _mockAbility.Object }]);
        var abilityManager = _system.AddUser(_mockUser.Object);
        var abilityEvents = new List<AbilityUserEvent>();
        abilityManager.AbilityEvent += abilityEvent => abilityEvents.Add(abilityEvent);
        _mockEffect.Setup(effect => effect.Apply(It.IsAny<IEffectContext>()))
            .Callback<IEffectContext>(context => context.BlockAbilities(ability => true));
        ApplyLastingEffect();

        // Act
        _sut.Dispose();

        // Assert
        Assert.Empty(Assert.Single(abilityManager.Handlers).Blockers);
        Assert.IsType<AbilityUnblockedEvent>(abilityEvents.Last());
    }

    #endregion

    #region Update

    [Fact]
    public void Update_ActiveEffect_AdvancesEffect()
    {
        // Arrange
        var effectHandler = ApplyLastingEffect();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(2), effectHandler.Runtime);
    }

    #endregion

    #region GetBlockers

    [Fact]
    public void GetBlockers_EffectBlocksAbility_ReturnsBlocker()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.Apply(It.IsAny<IEffectContext>()))
            .Callback<IEffectContext>(context => context.BlockAbilities(ability => true));
        var effectHandler = ApplyLastingEffect();

        // Act
        var blockers = _sut.GetBlockers(_mockAbility.Object);

        // Assert
        Assert.Same(effectHandler, Assert.Single(blockers).Effect);
    }

    [Fact]
    public void GetBlockers_NoBlockingEffects_ReturnsEmpty()
    {
        // Arrange
        ApplyLastingEffect();

        // Act
        var blockers = _sut.GetBlockers(_mockAbility.Object);

        // Assert
        Assert.Empty(blockers);
    }

    #endregion

    #region Helpers

    private EffectHandler ApplyLastingEffect()
    {
        var effectDetails = new EffectDetails { Effect = _mockEffect.Object, Lifetime = new Mock<IEffectLifetime>().Object };
        var context = new EffectExecutionContext(_mockServiceProvider.Object, new Mock<IAbilityUser>().Object, _mockAbility.Object,
            _mockParticipant.Object, _mockParticipant.Object, effectDetails);

        return _system.ApplyEffect(context)!;
    }

    #endregion
}
