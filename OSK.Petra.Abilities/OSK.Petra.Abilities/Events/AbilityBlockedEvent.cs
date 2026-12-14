using OSK.Petra.Abilities.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Events;

public class AbilityBlockedEvent(IAbilityUser abilityUser, IAbility ability, IReadOnlyCollection<AbilityBlocker> blockers) : AbilityEvent(abilityUser, ability)
{
    public IReadOnlyCollection<AbilityBlocker> Blockers { get; } = blockers;
}
