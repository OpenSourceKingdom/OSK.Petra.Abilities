using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the caster's ability manager when an execution starts applying an effect, before its modifiers and chance roll.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Followed by <see cref="AbilityEffectAppliedEvent"/> or <see cref="AbilityEffectFailedEvent"/>.</item>
/// </list>
/// </remarks>
public class AbilityEffectExecutionStartedEvent(IAbilityUser abilityUser, IAbility ability, IEffect effect, IAbilityTarget? target) : AbilityEffectEvent(abilityUser, ability, effect, target)
{
}
