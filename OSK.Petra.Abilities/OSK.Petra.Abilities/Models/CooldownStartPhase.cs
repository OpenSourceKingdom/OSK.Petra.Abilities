namespace OSK.Petra.Abilities.Models;

/// <summary>
/// When an ability's cooldown starts.
/// </summary>
public enum CooldownStartPhase
{
    /// <summary>
    /// The cooldown starts when the execution starts, so a cancelled execution keeps its cooldown.
    /// </summary>
    OnExecutionStart,

    /// <summary>
    /// The cooldown starts when the execution completes, including after a failed chance roll.
    /// </summary>
    OnExecutionComplete,

    /// <summary>
    /// The cooldown starts when the last effect of the execution wears off.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Effects aren't tracked over time yet, so a cooldown with this phase doesn't start.</item>
    /// </list>
    /// </remarks>
    OnEffectEnd
}
