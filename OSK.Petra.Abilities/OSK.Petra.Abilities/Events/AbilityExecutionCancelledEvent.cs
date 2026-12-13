using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public class AbilityExecutionCancelledEvent(IAbilityUser abilityUser, IAbility ability) : AbilityEvent(abilityUser, ability)
{
}
