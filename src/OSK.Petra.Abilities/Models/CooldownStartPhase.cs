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
    /// <item>Until then, executing the ability returns <see cref="AbilityExecutionStatusCode.WaitingOnActiveEffects"/>.</item>
    /// <item>If no effect is still active after the execution, including after a failed chance roll, the cooldown starts when the execution completes.</item>
    /// <item>An execution that fails to find targets doesn't start the cooldown.</item>
    /// </list>
    /// </remarks>
    OnEffectEnd
}
