using System;

namespace OSK.Petra.Abilities.Models;

public interface IEffect
{
    Guid Id { get; }

    string Name { get; }

    string Description { get; }

    string[] Tags { get; }

    /// <summary>
    /// What happens when the effect is applied to an owner that already has it.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Stacks are counted per effect <see cref="Id"/> on an owner, whoever cast them, and the effect keeps the details, initiator and ability it was first applied with.</item>
    /// <item>Stacks are capped by <see cref="EffectDetails.MaxStacks"/>. At the cap, only a lifetime refresh still happens.</item>
    /// <item>A refresh restarts <see cref="IEffectContext.Runtime"/> and <see cref="IEffectContext.ExecutionCount"/>, so the schedule starts over.</item>
    /// </list>
    /// </remarks>
    EffectStackIncrementBehavior StackIncrementBehavior { get; }

    /// <summary>
    /// What happens when the effect's lifetime completes while it has more than one stack.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item><see cref="EffectStackReductionBehavior.Single"/> removes one stack and restarts the lifetime. <see cref="EffectStackReductionBehavior.All"/> ends the effect.</item>
    /// </list>
    /// </remarks>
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

    /// <summary>
    /// Runs the effect, each time its <see cref="EffectDetails.Scheduler"/> says it should execute.
    /// </summary>
    void Apply(IEffectContext context);

    /// <summary>
    /// Called once when the effect ends, so it can undo anything it changed, like a stat buff.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Called when the effect expires, is terminated, or its manager is disposed.</item>
    /// <item>Also called for instant effects, right after their only <see cref="Apply"/>.</item>
    /// </list>
    /// </remarks>
    void Remove(IEffectContext context);
}
