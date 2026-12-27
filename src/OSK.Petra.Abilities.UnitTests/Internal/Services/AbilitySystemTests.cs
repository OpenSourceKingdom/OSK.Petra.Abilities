using Moq;
using OSK.Petra.Abilities.Internal.Services;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Probabilities.Ports;
using OSK.Petra.Provisions.Models;

namespace OSK.Petra.Abilities.UnitTests.Internal.Services;

public class AbilitySystemTests
{
    #region Variables

    private readonly Mock<IProbabilityRoller> _mockProbabilityRoller;
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly Mock<IAbilityUser> _mockUser;
    private readonly Mock<IAbility> _mockAbility;
    private readonly List<AbilityDetails> _abilities;
    private readonly AbilitySystem _sut;

    #endregion

    #region Constructors

    public AbilitySystemTests()
    {
        _mockProbabilityRoller = new Mock<IProbabilityRoller>();
        _mockServiceProvider = new Mock<IServiceProvider>();

        _mockAbility = new Mock<IAbility>();
        _mockAbility.Setup(ability => ability.Id).Returns(Guid.NewGuid());
        _abilities = [new AbilityDetails { Ability = _mockAbility.Object }];

        _mockUser = new Mock<IAbilityUser>();
        _mockUser.Setup(user => user.GetAbilityDetails()).Returns(() => _abilities);
        _mockUser.Setup(user => user.GetAbilityModifiers()).Returns([]);
        _mockUser.Setup(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), It.IsAny<bool>()))
            .Returns(ProvisionExpenditureSummary.Empty);

        _sut = new AbilitySystem(_mockProbabilityRoller.Object, _mockServiceProvider.Object);
    }

    #endregion

    #region AddUser

    [Fact]
    public void AddUser_NullUser_ThrowsArgumentNullException()
    {
        // Arrange

        // Act
        var act = () => _sut.AddUser(null!);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void AddUser_UserAlreadyAdded_ReturnsExistingManager()
    {
        // Arrange
        var existingManager = _sut.AddUser(_mockUser.Object);

        // Act
        var manager = _sut.AddUser(_mockUser.Object);

        // Assert
        Assert.Same(existingManager, manager);
    }

    [Fact]
    public void AddUser_TargetedEffectWithoutTargetProvider_ThrowsInvalidOperationException()
    {
        // Arrange
        var mockEffect = new Mock<IEffect>();
        mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
        _abilities[0].Effects = [new EffectDetails { Effect = mockEffect.Object }];

        // Act
        var act = () => _sut.AddUser(_mockUser.Object);

        // Assert
        Assert.Throws<InvalidOperationException>(act);
    }

    [Fact]
    public void AddUser_AbilityDetailsWithoutAbility_ThrowsInvalidOperationException()
    {
        // Arrange
        _abilities.Add(new AbilityDetails { Ability = null! });

        // Act
        var act = () => _sut.AddUser(_mockUser.Object);

        // Assert
        Assert.Throws<InvalidOperationException>(act);
    }

    [Fact]
    public void AddUser_ValidUser_ReturnsManagerWithUserAbilities()
    {
        // Arrange

        // Act
        var manager = _sut.AddUser(_mockUser.Object);

        // Assert
        Assert.Same(_mockUser.Object, manager.User);
        var handler = Assert.Single(manager.Handlers);
        Assert.Same(_mockAbility.Object, handler.Ability);
    }

    [Fact]
    public void AddUser_PreviousManagerDisposed_ReturnsNewManager()
    {
        // Arrange
        var previousManager = _sut.AddUser(_mockUser.Object);
        previousManager.Dispose();

        // Act
        var manager = _sut.AddUser(_mockUser.Object);

        // Assert
        Assert.NotSame(previousManager, manager);
    }

    #endregion

    #region AddTarget

    [Fact]
    public void AddTarget_NullParticipant_ThrowsArgumentNullException()
    {
        // Arrange

        // Act
        var act = () => _sut.AddTarget(null!);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void AddTarget_ParticipantAlreadyAdded_ReturnsExistingManager()
    {
        // Arrange
        var mockTarget = new Mock<IAbilityTarget>();
        var existingManager = _sut.AddTarget(mockTarget.Object);

        // Act
        var manager = _sut.AddTarget(mockTarget.Object);

        // Assert
        Assert.Same(existingManager, manager);
        Assert.Same(mockTarget.Object, manager.Participant);
    }

    #endregion

    #region TryGetAbilityManager

    [Fact]
    public void TryGetAbilityManager_NullUser_ThrowsArgumentNullException()
    {
        // Arrange

        // Act
        var act = () => _sut.TryGetAbilityManager(null!, out _);

        // Assert
        Assert.Throws<ArgumentNullException>(() => act());
    }

    [Fact]
    public void TryGetAbilityManager_UserNotAdded_ReturnsFalse()
    {
        // Arrange

        // Act
        var found = _sut.TryGetAbilityManager(_mockUser.Object, out var manager);

        // Assert
        Assert.False(found);
        Assert.Null(manager);
    }

    [Fact]
    public void TryGetAbilityManager_UserAdded_ReturnsTrueWithExistingManager()
    {
        // Arrange
        var existingManager = _sut.AddUser(_mockUser.Object);

        // Act
        var found = _sut.TryGetAbilityManager(_mockUser.Object, out var manager);

        // Assert
        Assert.True(found);
        Assert.Same(existingManager, manager);
    }

    #endregion

    #region TryGetEffectManager

    [Fact]
    public void TryGetEffectManager_NullParticipant_ThrowsArgumentNullException()
    {
        // Arrange

        // Act
        var act = () => _sut.TryGetEffectManager(null!, out _);

        // Assert
        Assert.Throws<ArgumentNullException>(() => act());
    }

    [Fact]
    public void TryGetEffectManager_ParticipantWithoutManager_ReturnsFalse()
    {
        // Arrange
        var mockTarget = new Mock<IAbilityTarget>();

        // Act
        var found = _sut.TryGetEffectManager(mockTarget.Object, out var manager);

        // Assert
        Assert.False(found);
        Assert.Null(manager);
    }

    [Fact]
    public void TryGetEffectManager_ParticipantAdded_ReturnsTrueWithExistingManager()
    {
        // Arrange
        var mockTarget = new Mock<IAbilityTarget>();
        var existingManager = _sut.AddTarget(mockTarget.Object);

        // Act
        var found = _sut.TryGetEffectManager(mockTarget.Object, out var manager);

        // Assert
        Assert.True(found);
        Assert.Same(existingManager, manager);
    }

    #endregion

    #region RemoveParticipant

    [Fact]
    public void RemoveParticipant_NullParticipant_ThrowsArgumentNullException()
    {
        // Arrange

        // Act
        var act = () => _sut.RemoveParticipant(null!);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void RemoveParticipant_AddedUser_DisposesManager()
    {
        // Arrange
        var manager = _sut.AddUser(_mockUser.Object);

        // Act
        _sut.RemoveParticipant(_mockUser.Object);

        // Assert
        Assert.Empty(manager.Handlers);
        Assert.NotSame(manager, _sut.AddUser(_mockUser.Object));
    }

    [Fact]
    public void RemoveParticipant_TargetWithEffectManager_DisposesEffectManager()
    {
        // Arrange
        var mockTarget = new Mock<IAbilityTarget>();
        var effectManager = _sut.AddTarget(mockTarget.Object);

        // Act
        _sut.RemoveParticipant(mockTarget.Object);

        // Assert
        Assert.NotSame(effectManager, _sut.AddTarget(mockTarget.Object));
    }

    [Fact]
    public void RemoveParticipant_ParticipantWithoutManager_KeepsOtherManagers()
    {
        // Arrange
        var manager = _sut.AddUser(_mockUser.Object);

        // Act
        _sut.RemoveParticipant(new Mock<IAbilityTarget>().Object);

        // Assert
        Assert.Single(manager.Handlers);
        Assert.Same(manager, _sut.AddUser(_mockUser.Object));
    }

    #endregion

    #region Update

    [Fact]
    public void Update_NegativeDeltaTime_ThrowsArgumentOutOfRangeException()
    {
        // Arrange

        // Act
        var act = () => _sut.Update(TimeSpan.FromSeconds(-1));

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void Update_UserWithAutoApplyAbility_ExecutesAbility()
    {
        // Arrange
        _mockAbility.Setup(ability => ability.AllowAutoApply).Returns(true);
        _sut.AddUser(_mockUser.Object);

        // Act
        _sut.Update(TimeSpan.FromSeconds(1));

        // Assert
        _mockUser.Verify(user => user.TryExpendProvisions(_mockAbility.Object, It.IsAny<IEnumerable<Provision>>(), true), Times.Once);
    }

    [Fact]
    public void Update_TargetWithLastingEffect_AdvancesEffect()
    {
        // Arrange
        var mockEffect = new Mock<IEffect>();
        mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.Required);
        mockEffect.Setup(effect => effect.CanApplyTo(It.IsAny<IAbilityUser>(), It.IsAny<IAbilityTarget>())).Returns(true);
        var mockTarget = new Mock<IAbilityTarget>();
        mockTarget.Setup(target => target.CanTarget).Returns(true);
        var mockTargetProvider = new Mock<IAbilityTargetProvider>();
        mockTargetProvider.Setup(provider => provider.IsReady).Returns(true);
        mockTargetProvider.Setup(provider => provider.GetTargets()).Returns([mockTarget.Object]);
        _abilities[0] = new AbilityDetails
        {
            Ability = _mockAbility.Object,
            TargetProvider = mockTargetProvider.Object,
            Effects = [new EffectDetails { Effect = mockEffect.Object, Lifetime = new Mock<IEffectLifetime>().Object }]
        };
        _sut.AddUser(_mockUser.Object).Handlers.Single().Execute();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(2), Assert.Single(_sut.AddTarget(mockTarget.Object).Handlers).Runtime);
    }

    [Fact]
    public void Update_EffectAppliedDuringUpdate_StartsCountingFromNextUpdate()
    {
        // Arrange
        _mockAbility.Setup(ability => ability.AllowAutoApply).Returns(true);
        var mockEffect = new Mock<IEffect>();
        mockEffect.Setup(effect => effect.Targeting).Returns(EffectTargeting.User);
        _abilities[0].Effects = [new EffectDetails { Effect = mockEffect.Object, Lifetime = new Mock<IEffectLifetime>().Object }];
        _sut.AddUser(_mockUser.Object);

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.Equal(TimeSpan.Zero, Assert.Single(_sut.AddTarget(_mockUser.Object).Handlers).Runtime);
    }

    [Fact]
    public void Update_DisposedManager_DoesNotUpdateManager()
    {
        // Arrange
        _mockAbility.Setup(ability => ability.AllowAutoApply).Returns(true);
        var manager = _sut.AddUser(_mockUser.Object);
        manager.Dispose();

        // Act
        _sut.Update(TimeSpan.FromSeconds(1));

        // Assert
        _mockUser.Verify(user => user.TryExpendProvisions(It.IsAny<IAbility>(), It.IsAny<IEnumerable<Provision>>(), It.IsAny<bool>()), Times.Never);
    }

    #endregion
}
