using OSK.Petra.Provisions.Models;
using System;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

public class AbilityDetails
{
    public IAbility Ability { get; init; }

    public AbilityCooldown? Cooldown { get; set; }

    public TimeSpan? ExecutionTime { get; set; }

    public IAbilityTargetProvider? TargetProvider { get; init; }

    public IEnumerable<Provision> RequiredProvisions { get; set; } = [];

    public double? Chance { get; set; }
}
