using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public class AbilityEffectTerminatedEvent(IAbilityUser abilityUser, IAbility ability, IEffect effect, IAbilityTarget? target) : AbilityEffectEvent(abilityUser, ability, effect, target)
{
}
