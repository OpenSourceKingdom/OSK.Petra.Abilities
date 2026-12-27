using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the ability manager when the last effect blocking an ability ends.
/// </summary>
public class AbilityUnblockedEvent(IAbilityUser abilityUser, IAbility ability) : AbilityEvent(abilityUser, ability)
{
}
