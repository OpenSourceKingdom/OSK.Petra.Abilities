using OSK.Petra.Abilities.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Events;

public class AbilitiesRefreshedEvent(IAbilityUser abilityUser, IReadOnlyCollection<IAbility> addedAbilities, IReadOnlyCollection<IAbility> removedAbilities) : AbilityUserEvent(abilityUser)
{
    public IReadOnlyCollection<IAbility> AddedAbilities { get; } = addedAbilities;

    public IReadOnlyCollection<IAbility> RemovedAbilities { get; } = removedAbilities;
}
