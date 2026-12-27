using OSK.Petra.Abilities.Models;
using System;

namespace OSK.Petra.Abilities.Schedulers;

/// <summary>
/// A scheduler that runs the effect once every interval.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>By default the effect also runs when it's applied, so a 6 second <see cref="Lifetimes.DurationLifetime"/> with a 1 second interval runs 6 times, at 0 to 5 seconds. Turn off <paramref name="executeImmediately"/> to wait one interval first, which gives 5 runs, since a run due at the moment the lifetime completes doesn't happen.</item>
/// <item>Runs are counted from the effect's runtime, so an update that covers several intervals catches up on all of them, as long as the lifetime hasn't completed.</item>
/// <item>The lifetime is checked first, so an update longer than the interval that also completes the lifetime drops the runs it skipped over. Keep intervals longer than your update step for exact run counts.</item>
/// </list>
/// </remarks>
/// <param name="interval">The time between runs.</param>
/// <param name="executeImmediately">Whether the effect also runs when it's applied, before the first interval has passed.</param>
/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="interval"/> is zero or negative.</exception>
public class IntervalScheduler(TimeSpan interval, bool executeImmediately = true) : IEffectScheduler
{
    #region Variables

    public TimeSpan Interval { get; } = interval > TimeSpan.Zero
        ? interval
        : throw new ArgumentOutOfRangeException(nameof(interval));

    public bool ExecuteImmediately { get; } = executeImmediately;

    #endregion

    #region IEffectScheduler

    public bool ShouldExecute(IEffectContext context)
    {
        var dueExecutions = (ulong)(context.Runtime.Ticks / Interval.Ticks);
        if (ExecuteImmediately)
        {
            dueExecutions++;
        }

        return context.ExecutionCount < dueExecutions;
    }

    #endregion
}
