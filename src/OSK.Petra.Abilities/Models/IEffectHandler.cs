using System;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// An effect that's active on a participant.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>The same instance updates as the effect runs, so it can be read every frame, for example to draw a buff icon with a timer.</item>
/// </list>
/// </remarks>
public interface IEffectHandler
{
    IEffect Effect { get; }

    /// <summary>
    /// The details the effect was first applied with, after effect modifiers.
    /// </summary>
    EffectDetails Details { get; }

    /// <summary>
    /// The user whose ability first applied the effect.
    /// </summary>
    IAbilityUser Initiator { get; }

    /// <summary>
    /// The ability that first applied the effect.
    /// </summary>
    IAbility Ability { get; }

    /// <summary>
    /// The participant whose effect manager holds the effect: the target, or the initiator for effects without a target.
    /// </summary>
    IAbilityParticipant Owner { get; }

    /// <summary>
    /// The target the effect was applied to, or null when it was applied without one.
    /// </summary>
    IAbilityTarget? Target { get; }

    ulong StackCount { get; }

    /// <summary>
    /// The time since the effect was applied, or since its lifetime last restarted.
    /// </summary>
    TimeSpan Runtime { get; }

    /// <summary>
    /// How far through its lifetime the effect is, from 0 to 1. Effects without a lifetime report 1.
    /// </summary>
    float Progress { get; }

    /// <summary>
    /// The time left until the effect's lifetime completes, or null when it has no known end, such as a permanent or proximity effect.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>When stacks wear off one at a time, this is the time left on the current stack.</item>
    /// <item>Without a timer, <see cref="Progress"/> can still be meaningful. For a proximity effect it's how close the effect is to breaking.</item>
    /// </list>
    /// </remarks>
    TimerState? Timer { get; }

    /// <summary>
    /// Ends the effect early and raises <see cref="Events.AbilityEffectTerminatedEvent"/>. Does nothing if it has already ended.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>All stacks are removed, <see cref="IEffect.Remove"/> is called and any abilities the effect was blocking are unblocked.</item>
    /// </list>
    /// </remarks>
    void Terminate();
}
