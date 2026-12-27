using OSK.Petra.Abilities.Models;
using System;

namespace OSK.Petra.Abilities.Lifetimes;

/// <summary>
/// A lifetime that completes once the effect has been active for a set duration.
/// </summary>
/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="duration"/> is negative.</exception>
public class DurationLifetime(TimeSpan duration) : IEffectLifetime
{
    #region Variables

    public TimeSpan Duration { get; } = duration >= TimeSpan.Zero
        ? duration
        : throw new ArgumentOutOfRangeException(nameof(duration));

    #endregion

    #region IEffectLifetime

    public bool IsComplete(IEffectContext context) => context.Runtime >= Duration;

    /// <summary>
    /// The share of the duration that has passed, from 0 to 1. A zero duration is always 1.
    /// </summary>
    public float GetCompletionProgress(IEffectContext context)
    {
        if (Duration == TimeSpan.Zero)
        {
            return 1f;
        }

        return (float)Math.Min(1d, context.Runtime.Ticks / (double)Duration.Ticks);
    }

    public TimerState? GetTimer(IEffectContext context)
    {
        var remaining = Duration - context.Runtime;
        return new TimerState(Duration, remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
    }

    #endregion
}
