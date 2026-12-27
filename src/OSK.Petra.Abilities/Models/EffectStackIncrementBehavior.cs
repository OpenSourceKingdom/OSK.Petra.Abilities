namespace OSK.Petra.Abilities.Models;

/// <summary>
/// What happens when an effect is applied to an owner that already has it.
/// </summary>
public enum EffectStackIncrementBehavior
{
    /// <summary>
    /// Adds a stack, up to <see cref="EffectDetails.MaxStacks"/>, without changing the lifetime.
    /// </summary>
    Add,

    /// <summary>
    /// Adds a stack, up to <see cref="EffectDetails.MaxStacks"/>, and restarts the lifetime and schedule. At the cap, it only restarts them.
    /// </summary>
    AddWithLifetimeRefresh
}
