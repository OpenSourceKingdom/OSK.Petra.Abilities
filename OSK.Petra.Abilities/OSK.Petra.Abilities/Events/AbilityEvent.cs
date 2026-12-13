using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public abstract class AbilityEvent(IAbilityUser abilityUser, IAbility ability) : AbilityUserEvent(abilityUser)
{
    public IAbility Ability { get; } = ability;
}
