using Moq;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Abilities.Schedulers;

namespace OSK.Petra.Abilities.UnitTests.Schedulers;

public class IntervalSchedulerTests
{
    #region Variables

    private readonly Mock<IEffectContext> _mockContext;
    private readonly IntervalScheduler _sut;

    #endregion

    #region Constructors

    public IntervalSchedulerTests()
    {
        _mockContext = new Mock<IEffectContext>();
        _sut = new IntervalScheduler(TimeSpan.FromSeconds(1));
    }

    #endregion

    #region IntervalScheduler

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void IntervalScheduler_NonPositiveInterval_ThrowsArgumentOutOfRangeException(double intervalSeconds)
    {
        // Arrange
        var interval = TimeSpan.FromSeconds(intervalSeconds);

        // Act
        var act = () => new IntervalScheduler(interval);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    #endregion

    #region ShouldExecute

    [Theory]
    [InlineData(0, 0UL, true)]
    [InlineData(0, 1UL, false)]
    [InlineData(1, 1UL, true)]
    [InlineData(1, 2UL, false)]
    [InlineData(3.5, 1UL, true)]
    [InlineData(3.5, 4UL, false)]
    public void ShouldExecute_ExecuteImmediately_ReturnsWhetherARunIsDueIncludingApply(double runtimeSeconds, ulong executionCount, bool expected)
    {
        // Arrange
        SetState(runtimeSeconds, executionCount);

        // Act
        var result = _sut.ShouldExecute(_mockContext.Object);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, 0UL, false)]
    [InlineData(0.9, 0UL, false)]
    [InlineData(1, 0UL, true)]
    [InlineData(1, 1UL, false)]
    [InlineData(3.5, 3UL, false)]
    public void ShouldExecute_DelayedFirstRun_ReturnsWhetherAnIntervalIsDue(double runtimeSeconds, ulong executionCount, bool expected)
    {
        // Arrange
        var scheduler = new IntervalScheduler(TimeSpan.FromSeconds(1), executeImmediately: false);
        SetState(runtimeSeconds, executionCount);

        // Act
        var result = scheduler.ShouldExecute(_mockContext.Object);

        // Assert
        Assert.Equal(expected, result);
    }

    #endregion

    #region Helpers

    private void SetState(double runtimeSeconds, ulong executionCount)
    {
        _mockContext.Setup(context => context.Runtime).Returns(TimeSpan.FromSeconds(runtimeSeconds));
        _mockContext.Setup(context => context.ExecutionCount).Returns(executionCount);
    }

    #endregion
}
