using System;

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

    /// <summary>
    /// Whether the effect must be applied to a target.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>An ability with any effect that requires a target needs a <see cref="AbilityDetails.TargetProvider"/>, and fails if no targets are found when it executes.</item>
    /// <item>Effects that require a target are applied once per target. The others are applied once per execution, without a target.</item>
    /// </list>
    /// </remarks>
    bool RequiresTarget { get; }

    void Apply(IEffectContext context);
}
