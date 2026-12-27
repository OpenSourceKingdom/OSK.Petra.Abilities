namespace OSK.Petra.Abilities.Models;

/// <summary>
/// What happens when a stacked effect's lifetime completes.
/// </summary>
public enum EffectStackReductionBehavior
{
    /// <summary>
    /// Removes one stack and restarts the lifetime, so each stack wears off in turn. The effect ends with its last stack.
    /// </summary>
    Single,

    /// <summary>
    /// Ends the effect, removing every stack at once.
    /// </summary>
    All
}
