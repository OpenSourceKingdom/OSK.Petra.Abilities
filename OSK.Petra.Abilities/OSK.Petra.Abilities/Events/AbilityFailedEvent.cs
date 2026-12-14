using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public class AbilityFailedEvent(IAbilityUser abilityUser, IAbility ability, AbilityExecutionStatusCode status) : AbilityEvent(abilityUser, ability)
{
    public AbilityExecutionStatusCode StatusCode { get; } = status;
}
