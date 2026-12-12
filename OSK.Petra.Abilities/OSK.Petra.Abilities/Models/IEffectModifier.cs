using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public interface IEffectModifier
{
    double? Chance { get; }

    void Modify(IEffectExecutionContext context);
}
