using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised when an effect lands.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Raised on the caster's ability manager every time an effect lands, including instant effects and stacks onto an existing effect.</item>
/// <item>Also raised on the owner's effect manager when a lasting effect is first tracked there. A new stack raises <see cref="AbilityEffectStackChangedEvent"/> instead.</item>
/// </list>
/// </remarks>
public class AbilityEffectAppliedEvent(IAbilityUser abilityUser, IAbility ability, IEffect effect, IAbilityTarget? target) : AbilityEffectEvent(abilityUser, ability, effect, target)
{
}
