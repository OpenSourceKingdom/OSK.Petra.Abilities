using Moq;
using OSK.Petra.Abilities.Events;
using OSK.Petra.Abilities.Internal.Services;
using OSK.Petra.Abilities.Lifetimes;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Abilities.Schedulers;
using OSK.Petra.Probabilities.Ports;

namespace OSK.Petra.Abilities.UnitTests.Internal.Services;

public class EffectHandlerTests
{
    #region Variables

    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly Mock<IAbilityUser> _mockInitiator;
    private readonly Mock<IAbility> _mockAbility;
    private readonly Mock<IAbilityTarget> _mockTarget;
    private readonly Mock<IEffect> _mockEffect;
    private readonly Mock<IEffectLifetime> _mockLifetime;
    private readonly EffectDetails _details;
    private readonly AbilitySystem _system;
    private readonly EffectManager _effectManager;
    private readonly List<AbilityEffectEvent> _events = [];
    private readonly EffectHandler _sut;

    #endregion

    #region Constructors

    public EffectHandlerTests()
    {
        _mockServiceProvider = new Mock<IServiceProvider>();
        _mockInitiator = new Mock<IAbilityUser>();
        _mockAbility = new Mock<IAbility>();
        _mockTarget = new Mock<IAbilityTarget>();

        _mockEffect = new Mock<IEffect>();
        _mockEffect.Setup(effect => effect.Id).Returns(Guid.NewGuid());

        _mockLifetime = new Mock<IEffectLifetime>();
        _details = new EffectDetails { Effect = _mockEffect.Object, Lifetime = _mockLifetime.Object, MaxStacks = 3 };

        _system = new AbilitySystem(new Mock<IProbabilityRoller>().Object, _mockServiceProvider.Object);
        _effectManager = (EffectManager)_system.AddTarget(_mockTarget.Object);
        _effectManager.EffectEvent += effectEvent => _events.Add(effectEvent);

        _sut = new EffectHandler(_system, _mockServiceProvider.Object, _mockInitiator.Object, _mockAbility.Object,
            _mockTarget.Object, _mockTarget.Object, _details);
    }

    #endregion

    #region Progress

    [Fact]
    public void Progress_WithLifetime_ReturnsLifetimeProgress()
    {
        // Arrange
        _mockLifetime.Setup(lifetime => lifetime.GetCompletionProgress(_sut)).Returns(0.25f);

        // Act
        var progress = _sut.Progress;

        // Assert
        Assert.Equal(0.25f, progress);
    }

    [Fact]
    public void Progress_WithoutLifetime_ReturnsOne()
    {
        // Arrange
        _details.Lifetime = null;

        // Act
        var progress = _sut.Progress;

        // Assert
        Assert.Equal(1f, progress);
    }

    #endregion

    #region Timer

    [Fact]
    public void Timer_DurationLifetime_ReturnsRemainingTime()
    {
        // Arrange
        _details.Lifetime = new DurationLifetime(TimeSpan.FromSeconds(5));
        _sut.Update(TimeSpan.FromSeconds(2));

        // Act
        var timer = _sut.Timer;

        // Assert
        Assert.Equal(new TimerState(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(3)), timer);
    }

    [Fact]
    public void Timer_PermanentLifetime_ReturnsNull()
    {
        // Arrange
        _details.Lifetime = new PermanentLifetime();

        // Act
        var timer = _sut.Timer;

        // Assert
        Assert.Null(timer);
    }

    #endregion

    #region Terminate

    [Fact]
    public void Terminate_TrackedEffect_RemovesEffectAndRaisesTerminatedEvent()
    {
        // Arrange
        _effectManager.Add(_sut);

        // Act
        _sut.Terminate();

        // Assert
        Assert.True(_sut.HasEnded);
        Assert.Empty(_effectManager.Handlers);
        _mockEffect.Verify(effect => effect.Remove(_sut), Times.Once);
        Assert.IsType<AbilityEffectTerminatedEvent>(_events.Last());
    }

    [Fact]
    public void Terminate_AlreadyEnded_DoesNotRemoveEffectAgain()
    {
        // Arrange
        _sut.Terminate();

        // Act
        _sut.Terminate();

        // Assert
        _mockEffect.Verify(effect => effect.Remove(It.IsAny<IEffectContext>()), Times.Once);
    }

    #endregion

    #region BlockAbilities

    [Fact]
    public void BlockAbilities_MatchingAbility_BlocksAbility()
    {
        // Arrange

        // Act
        _sut.BlockAbilities(ability => ability == _mockAbility.Object);

        // Assert
        Assert.True(_sut.Blocks(_mockAbility.Object));
        Assert.False(_sut.Blocks(new Mock<IAbility>().Object));
    }

    [Fact]
    public void BlockAbilities_EndedEffect_DoesNotBlock()
    {
        // Arrange
        _sut.Terminate();

        // Act
        _sut.BlockAbilities(ability => true);

        // Assert
        Assert.False(_sut.HasBlocks);
        Assert.False(_sut.Blocks(_mockAbility.Object));
    }

    #endregion

    #region TerminateEffects

    [Fact]
    public void TerminateEffects_MatchingEffects_TerminatesOtherEffectsButNotItself()
    {
        // Arrange
        var mockOtherEffect = new Mock<IEffect>();
        mockOtherEffect.Setup(effect => effect.Id).Returns(Guid.NewGuid());
        var otherHandler = new EffectHandler(_system, _mockServiceProvider.Object, _mockInitiator.Object, _mockAbility.Object,
            _mockTarget.Object, _mockTarget.Object, new EffectDetails { Effect = mockOtherEffect.Object });
        _effectManager.Add(otherHandler);
        _effectManager.Add(_sut);

        // Act
        _sut.TerminateEffects(effectHandler => true);

        // Assert
        Assert.True(otherHandler.HasEnded);
        Assert.False(_sut.HasEnded);
        Assert.Same(_sut, Assert.Single(_effectManager.Handlers));
    }

    #endregion

    #region Start

    [Fact]
    public void Start_NoScheduler_AppliesEffectOnce()
    {
        // Arrange

        // Act
        _sut.Start();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(_sut), Times.Once);
        Assert.Equal(1UL, _sut.ExecutionCount);
    }

    [Fact]
    public void Start_SchedulerAllowsTwoExecutions_AppliesEffectTwice()
    {
        // Arrange
        var mockScheduler = new Mock<IEffectScheduler>();
        mockScheduler.SetupSequence(scheduler => scheduler.ShouldExecute(It.IsAny<IEffectContext>())).Returns(true).Returns(true).Returns(false);
        _details.Scheduler = mockScheduler.Object;

        // Act
        _sut.Start();

        // Assert
        _mockEffect.Verify(effect => effect.Apply(_sut), Times.Exactly(2));
    }

    [Fact]
    public void Start_NoLifetime_EndsAndRemovesEffect()
    {
        // Arrange
        _details.Lifetime = null;

        // Act
        _sut.Start();

        // Assert
        Assert.True(_sut.HasEnded);
        _mockEffect.Verify(effect => effect.Apply(_sut), Times.Once);
        _mockEffect.Verify(effect => effect.Remove(_sut), Times.Once);
    }

    [Fact]
    public void Start_LifetimeAlreadyComplete_EndsWithoutApplyingEffect()
    {
        // Arrange
        _mockLifetime.Setup(lifetime => lifetime.IsComplete(It.IsAny<IEffectContext>())).Returns(true);

        // Act
        _sut.Start();

        // Assert
        Assert.True(_sut.HasEnded);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
        _mockEffect.Verify(effect => effect.Remove(_sut), Times.Once);
    }

    [Fact]
    public void Start_LifetimeNotComplete_KeepsEffectActive()
    {
        // Arrange

        // Act
        _sut.Start();

        // Assert
        Assert.False(_sut.HasEnded);
        _mockEffect.Verify(effect => effect.Remove(It.IsAny<IEffectContext>()), Times.Never);
    }

    #endregion

    #region Update

    [Fact]
    public void Update_DeltaTime_AdvancesRuntime()
    {
        // Arrange
        _sut.Start();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(2), _sut.Runtime);
    }

    [Fact]
    public void Update_PeriodicSchedulerDue_AppliesEffectForEachMissedExecution()
    {
        // Arrange
        var mockScheduler = new Mock<IEffectScheduler>();
        mockScheduler.Setup(scheduler => scheduler.ShouldExecute(It.IsAny<IEffectContext>()))
            .Returns<IEffectContext>(context => context.ExecutionCount <= context.Runtime.TotalSeconds);
        _details.Scheduler = mockScheduler.Object;
        _sut.Start();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        _mockEffect.Verify(effect => effect.Apply(_sut), Times.Exactly(3));
    }

    [Fact]
    public void Update_LifetimeComplete_ExpiresEffectAndRaisesExpiredEvent()
    {
        // Arrange
        _mockLifetime.Setup(lifetime => lifetime.IsComplete(It.IsAny<IEffectContext>()))
            .Returns<IEffectContext>(context => context.Runtime >= TimeSpan.FromSeconds(3));
        _sut.Start();
        _effectManager.Add(_sut);

        // Act
        _sut.Update(TimeSpan.FromSeconds(3));

        // Assert
        Assert.True(_sut.HasEnded);
        Assert.Empty(_effectManager.Handlers);
        _mockEffect.Verify(effect => effect.Remove(_sut), Times.Once);
        Assert.IsType<AbilityEffectExpiredEvent>(_events.Last());
    }

    [Fact]
    public void Update_SingleReductionWithStacks_RemovesOneStackAndRestartsLifetime()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.StackReductionBehavior).Returns(EffectStackReductionBehavior.Single);
        _mockLifetime.Setup(lifetime => lifetime.IsComplete(It.IsAny<IEffectContext>()))
            .Returns<IEffectContext>(context => context.Runtime >= TimeSpan.FromSeconds(3));
        _sut.Start();
        _effectManager.Add(_sut);
        _sut.AddStack();

        // Act
        _sut.Update(TimeSpan.FromSeconds(3));

        // Assert
        Assert.False(_sut.HasEnded);
        Assert.Equal(1UL, _sut.StackCount);
        Assert.Equal(TimeSpan.Zero, _sut.Runtime);
        var stackChangedEvent = Assert.IsType<AbilityEffectStackChangedEvent>(_events.Last());
        Assert.Equal(2UL, stackChangedEvent.PreviousStackCount);
        Assert.Equal(1UL, stackChangedEvent.NewStackCount);
    }

    [Fact]
    public void Update_AllReductionWithStacks_ExpiresEffect()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.StackReductionBehavior).Returns(EffectStackReductionBehavior.All);
        _mockLifetime.Setup(lifetime => lifetime.IsComplete(It.IsAny<IEffectContext>()))
            .Returns<IEffectContext>(context => context.Runtime >= TimeSpan.FromSeconds(3));
        _sut.Start();
        _sut.AddStack();

        // Act
        _sut.Update(TimeSpan.FromSeconds(3));

        // Assert
        Assert.True(_sut.HasEnded);
    }

    [Theory]
    [InlineData(0.016)]
    [InlineData(0.25)]
    [InlineData(1)]
    public void Update_DurationLifetimeWithIntervalScheduler_RunsOncePerIntervalUntilLifetimeCompletes(double deltaSeconds)
    {
        // Arrange
        _details.Lifetime = new DurationLifetime(TimeSpan.FromSeconds(6));
        _details.Scheduler = new IntervalScheduler(TimeSpan.FromSeconds(1));
        _sut.Start();

        // Act
        while (!_sut.HasEnded)
        {
            _sut.Update(TimeSpan.FromSeconds(deltaSeconds));
        }

        // Assert
        _mockEffect.Verify(effect => effect.Apply(_sut), Times.Exactly(6));
    }

    [Fact]
    public void Update_LifetimeCompletesWhileSchedulerDue_DoesNotApplyEffect()
    {
        // Arrange
        _details.Lifetime = new DurationLifetime(TimeSpan.FromSeconds(2));
        _details.Scheduler = new IntervalScheduler(TimeSpan.FromSeconds(1), executeImmediately: false);
        _sut.Start();

        // Act
        _sut.Update(TimeSpan.FromSeconds(3));

        // Assert
        Assert.True(_sut.HasEnded);
        _mockEffect.Verify(effect => effect.Apply(It.IsAny<IEffectContext>()), Times.Never);
    }

    [Fact]
    public void Update_EndedEffect_DoesNotAdvanceRuntime()
    {
        // Arrange
        _sut.Terminate();

        // Act
        _sut.Update(TimeSpan.FromSeconds(2));

        // Assert
        Assert.Equal(TimeSpan.Zero, _sut.Runtime);
    }

    #endregion

    #region AddStack

    [Fact]
    public void AddStack_BelowMaxStacks_AddsStackAndRaisesStackChangedEvent()
    {
        // Arrange
        _effectManager.Add(_sut);

        // Act
        _sut.AddStack();

        // Assert
        Assert.Equal(2UL, _sut.StackCount);
        Assert.Equal(2UL, Assert.IsType<AbilityEffectStackChangedEvent>(_events.Last()).NewStackCount);
    }

    [Fact]
    public void AddStack_AtMaxStacks_KeepsStackCount()
    {
        // Arrange
        _sut.AddStack();
        _sut.AddStack();

        // Act
        _sut.AddStack();

        // Assert
        Assert.Equal(3UL, _sut.StackCount);
    }

    [Fact]
    public void AddStack_NoMaxStacks_KeepsSingleStack()
    {
        // Arrange
        _details.MaxStacks = null;

        // Act
        _sut.AddStack();

        // Assert
        Assert.Equal(1UL, _sut.StackCount);
    }

    [Fact]
    public void AddStack_AddWithLifetimeRefresh_RestartsLifetimeAndRaisesRefreshedEvent()
    {
        // Arrange
        _mockEffect.Setup(effect => effect.StackIncrementBehavior).Returns(EffectStackIncrementBehavior.AddWithLifetimeRefresh);
        _sut.Start();
        _effectManager.Add(_sut);
        _sut.Update(TimeSpan.FromSeconds(2));

        // Act
        _sut.AddStack();

        // Assert
        Assert.Equal(TimeSpan.Zero, _sut.Runtime);
        Assert.Equal(0UL, _sut.ExecutionCount);
        Assert.IsType<AbilityEffectRefreshedEvent>(_events.Last());
    }

    [Fact]
    public void AddStack_AddWithoutRefresh_KeepsRuntime()
    {
        // Arrange
        _sut.Start();
        _sut.Update(TimeSpan.FromSeconds(2));

        // Act
        _sut.AddStack();

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(2), _sut.Runtime);
    }

    #endregion
}
