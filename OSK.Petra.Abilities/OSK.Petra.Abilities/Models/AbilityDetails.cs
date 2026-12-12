using OSK.Petra.Provisions.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public class AbilityDetails
{
    public IAbility Ability { get; init; }

    public AbilityCooldown? Cooldown { get; init; }

    public TimeSpan? ExecutionTime { get; set; }

    public IAbilityTargetProvider? TargetProvider { get; init; }

    public IEnumerable<Provision> RequiredProvisions { get; set; } = [];

    public float? Chance { get; }
}
