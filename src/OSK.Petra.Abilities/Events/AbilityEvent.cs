using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// The base for events about one of a user's abilities.
/// </summary>
public abstract class AbilityEvent(IAbilityUser abilityUser, IAbility ability) : AbilityUserEvent(abilityUser)
{
    public IAbility Ability { get; } = ability;
}
