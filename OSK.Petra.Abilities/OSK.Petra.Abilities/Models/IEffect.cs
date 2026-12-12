using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public interface IEffect
{
    Guid Id { get; }

    string Name { get; }

    string Description { get; }

    string[] Tags { get; }

    IEffectLifetime Lifetime { get; }

    EffectStackIncrementBehavior StackIncrementBehavior { get; }

    EffectStackReductionBehavior StackReductionBehavior { get; }

    void Apply(IEffectContext context);
}
