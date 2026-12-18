using System;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// An applied effect, as seen by the effect, its lifetime and its scheduler.
/// </summary>
public interface IEffectContext
{
    /// <summary>
    /// The application's services, for effects that need game systems such as a damage or stats service.
    /// </summary>
    IServiceProvider Services { get; }

    /// <summary>
    /// The user whose ability first applied the effect.
    /// </summary>
    IAbilityUser Initiator { get; }

    /// <summary>
    /// The ability that first applied the effect.
    /// </summary>
    IAbility Ability { get; }

    IEffect AppliedEffect { get; }

    /// <summary>
    /// The details the effect was first applied with, after effect modifiers.
    /// </summary>
    EffectDetails Details { get; }

    /// <summary>
    /// The participant whose effect manager holds the effect: the target, or the initiator for effects without a target.
    /// </summary>
    IAbilityParticipant Owner { get; }

    /// <summary>
    /// The target the effect was applied to, or null for effects that don't require a target.
    /// </summary>
    IAbilityTarget? Target { get; }

    /// <summary>
    /// The effect's current stacks. Effects that scale with stacks should read this each time they're applied.
    /// </summary>
    ulong StackCount { get; }

    /// <summary>
    /// The time since the effect was applied, or since its lifetime last restarted.
    /// </summary>
    TimeSpan Runtime { get; }

    /// <summary>
    /// How many times the effect has run since it was applied, or since its lifetime last restarted.
    /// </summary>
    ulong ExecutionCount { get; }

    /// <summary>
    /// Blocks the owner's abilities that match the predicate, for as long as this effect is active.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>A stun is <c>ability =&gt; true</c>, and a silence can check the ability's tags.</item>
    /// <item>The block is lifted when the effect ends, so a block from an instant effect has no lasting impact.</item>
    /// </list>
    /// </remarks>
    void BlockAbilities(Func<IAbility, bool> predicate);

    /// <summary>
    /// Terminates the owner's other active effects that match the predicate, for cleanses and dispels.
    /// </summary>
    void TerminateEffects(Func<IEffectHandler, bool> predicate);
}
