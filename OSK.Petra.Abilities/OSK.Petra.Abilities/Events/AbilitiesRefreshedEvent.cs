using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public class AbilitiesRefreshedEvent(IAbilityUser abilityUser) : AbilityUserEvent(abilityUser)
{
}
