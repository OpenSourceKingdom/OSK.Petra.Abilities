using System;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// A countdown at a point in time, for showing timers and progress bars.
/// </summary>
/// <param name="Duration">The total time the countdown runs for.</param>
/// <param name="TimeRemaining">The time left, or <see cref="TimeSpan.Zero"/> once it has passed.</param>
public readonly record struct TimerState(TimeSpan Duration, TimeSpan TimeRemaining)
{
    /// <summary>
    /// The share of the duration that has passed, from 0 to 1. A zero duration is always 1.
    /// </summary>
    public float Progress => Duration <= TimeSpan.Zero
        ? 1f
        : (float)Math.Clamp(1d - TimeRemaining.Ticks / (double)Duration.Ticks, 0d, 1d);
}
