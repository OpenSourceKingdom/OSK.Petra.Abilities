using Moq;
using OSK.Petra.Abilities.Lifetimes;
using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.UnitTests.Lifetimes;

public class DurationLifetimeTests
{
    #region Variables

    private readonly Mock<IEffectContext> _mockContext;
    private readonly DurationLifetime _sut;

    #endregion

    #region Constructors

    public DurationLifetimeTests()
    {
        _mockContext = new Mock<IEffectContext>();
        _sut = new DurationLifetime(TimeSpan.FromSeconds(4));
    }

    #endregion

    #region DurationLifetime

    [Fact]
    public void DurationLifetime_NegativeDuration_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var duration = TimeSpan.FromSeconds(-1);

        // Act
        var act = () => new DurationLifetime(duration);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void DurationLifetime_ZeroDuration_SetsDuration()
    {
        // Arrange

        // Act
        var result = new DurationLifetime(TimeSpan.Zero);

        // Assert
        Assert.Equal(TimeSpan.Zero, result.Duration);
    }

    #endregion

    #region IsComplete

    [Theory]
    [InlineData(0, false)]
    [InlineData(3.9, false)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    public void IsComplete_Runtime_ReturnsWhetherDurationReached(double runtimeSeconds, bool expected)
    {
        // Arrange
        _mockContext.Setup(context => context.Runtime).Returns(TimeSpan.FromSeconds(runtimeSeconds));

        // Act
        var result = _sut.IsComplete(_mockContext.Object);

        // Assert
        Assert.Equal(expected, result);
    }

    #endregion

    #region GetCompletionProgress

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(1, 0.25f)]
    [InlineData(4, 1f)]
    [InlineData(8, 1f)]
    public void GetCompletionProgress_Runtime_ReturnsClampedShareOfDuration(double runtimeSeconds, float expected)
    {
        // Arrange
        _mockContext.Setup(context => context.Runtime).Returns(TimeSpan.FromSeconds(runtimeSeconds));

        // Act
        var result = _sut.GetCompletionProgress(_mockContext.Object);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void GetCompletionProgress_ZeroDuration_ReturnsOne()
    {
        // Arrange
        var lifetime = new DurationLifetime(TimeSpan.Zero);
        _mockContext.Setup(context => context.Runtime).Returns(TimeSpan.Zero);

        // Act
        var result = lifetime.GetCompletionProgress(_mockContext.Object);

        // Assert
        Assert.Equal(1f, result);
    }

    #endregion

    #region GetTimer

    [Theory]
    [InlineData(0, 4)]
    [InlineData(1, 3)]
    [InlineData(4, 0)]
    [InlineData(8, 0)]
    public void GetTimer_Runtime_ReturnsDurationAndClampedRemainingTime(double runtimeSeconds, double expectedRemainingSeconds)
    {
        // Arrange
        _mockContext.Setup(context => context.Runtime).Returns(TimeSpan.FromSeconds(runtimeSeconds));

        // Act
        var result = _sut.GetTimer(_mockContext.Object);

        // Assert
        Assert.Equal(new TimerState(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(expectedRemainingSeconds)), result);
    }

    #endregion
}
