namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Decides how long an applied effect lasts.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Lifetimes are shared by every target an effect lands on, so they shouldn't hold state. The library tracks <see cref="IEffectContext.Runtime"/> and <see cref="IEffectContext.ExecutionCount"/> for each applied effect.</item>
/// <item>The library includes <see cref="Lifetimes.DurationLifetime"/>, <see cref="Lifetimes.PermanentLifetime"/> and <see cref="Lifetimes.ProximityLifetime"/>.</item>
/// <item>An effect without a lifetime is instant: it's applied and ends straight away, without being tracked.</item>
/// </list>
/// </remarks>
public interface IEffectLifetime
{
    /// <summary>
    /// Whether the effect has reached the end of its lifetime. Checked when the effect is applied and at each update, before the scheduler, so a completed effect doesn't run again.
    /// </summary>
    bool IsComplete(IEffectContext context);

    /// <summary>
    /// How far through its lifetime the effect is, from 0 to 1.
    /// </summary>
    float GetCompletionProgress(IEffectContext context);

    /// <summary>
    /// The time left until the lifetime completes, or null when that isn't known.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Returns null unless it's implemented, so only lifetimes that end at a set time need to.</item>
    /// </list>
    /// </remarks>
    TimerState? GetTimer(IEffectContext context) => null;
}
