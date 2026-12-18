using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the owner's effect manager when a tracked effect's lifetime completes and the effect ends.
/// </summary>
public class AbilityEffectExpiredEvent(IAbilityUser abilityUser, IAbility ability, IEffect effect, IAbilityTarget? target) : AbilityEffectEvent(abilityUser, ability, effect, target)
{
}
