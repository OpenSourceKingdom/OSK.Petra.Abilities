using OSK.Petra.Abilities.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Events;

public abstract class AbilityEvent(IAbility ability)
{
    public IAbility Ability { get; } = ability;
}
