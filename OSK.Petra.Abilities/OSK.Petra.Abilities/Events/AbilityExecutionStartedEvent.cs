using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public class AbilityExecutionStartedEvent(IAbilityUser abilityUser, IAbility ability) : AbilityEvent(abilityUser, ability)
{
}
