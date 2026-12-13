using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public abstract class AbilityUserEvent(IAbilityUser abilityUser): IAbilitySystemEvent
{
    public IAbilityUser AbilityUser { get; } = abilityUser;
}
