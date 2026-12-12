using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityModifier
{
    double? Chance { get; }

    void Modify(IAbilityExecutionContext context);
}
