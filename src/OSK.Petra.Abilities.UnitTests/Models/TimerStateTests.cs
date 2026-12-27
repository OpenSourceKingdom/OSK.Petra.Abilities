using OSK.Petra.Abilities.Models;
using System;
using Xunit;

namespace OSK.Petra.Abilities.UnitTests.Models;

public class TimerStateTests
{
    #region Progress

    [Theory]
    [InlineData(4, 4, 0f)]
    [InlineData(4, 1, 0.75f)]
    [InlineData(4, 0, 1f)]
    [InlineData(4, 5, 0f)]
    [InlineData(4, -1, 1f)]
    [InlineData(0, 0, 1f)]
    public void Progress_DurationAndTimeRemaining_ReturnsShareOfDurationPassedFromZeroToOne(double durationSeconds,
        double remainingSeconds, float expectedProgress)
    {
        // Arrange
        var timer = new TimerState(TimeSpan.FromSeconds(durationSeconds), TimeSpan.FromSeconds(remainingSeconds));

        // Act
        var progress = timer.Progress;

        // Assert
        Assert.Equal(expectedProgress, progress);
    }

    #endregion
}
