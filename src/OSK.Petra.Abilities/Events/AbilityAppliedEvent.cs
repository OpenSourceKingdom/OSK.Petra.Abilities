using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the ability manager when a completed execution passes its chance roll, once per target or once with no target.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Raised before that target's effects are applied.</item>
/// </list>
/// </remarks>
public class AbilityAppliedEvent(IAbilityUser abilityUser, IAbility ability, IAbilityTarget? target) : AbilityEvent(abilityUser, ability)
{
    /// <summary>
    /// The target the ability applied to, or null when the execution had no targets.
    /// </summary>
    public IAbilityTarget? Target { get; } = target;
}
