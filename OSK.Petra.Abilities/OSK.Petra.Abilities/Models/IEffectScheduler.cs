namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Decides when an applied effect runs during its lifetime.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Schedulers are shared by every target an effect lands on, so they shouldn't hold state. They read <see cref="IEffectContext.Runtime"/> and <see cref="IEffectContext.ExecutionCount"/> instead.</item>
/// <item>Asked again after each execution until it returns false, so a long update can catch up on several executions. It must eventually return false.</item>
/// <item>A single apply is <c>context.ExecutionCount == 0</c>, and every 2 seconds is <c>context.ExecutionCount &lt;= context.Runtime / 2s</c>.</item>
/// <item>An effect without a scheduler runs once, when it's applied.</item>
/// </list>
/// </remarks>
public interface IEffectScheduler
{
    bool ShouldExecute(IEffectContext context);
}
