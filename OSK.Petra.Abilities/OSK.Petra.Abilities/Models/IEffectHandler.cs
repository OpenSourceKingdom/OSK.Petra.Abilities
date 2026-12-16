using System;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// An effect that's active on a participant.
/// </summary>
public interface IEffectHandler
{
    IEffect Effect { get; }

    EffectDetails Details { get; }

    IAbilityUser Initiator { get; }

    IAbility Ability { get; }

    IAbilityParticipant Owner { get; }

    IAbilityTarget? Target { get; }

    ulong StackCount { get; }

    TimeSpan Runtime { get; }

    /// <summary>
    /// How far through its lifetime the effect is, from 0 to 1.
    /// </summary>
    float Progress { get; }

    /// <summary>
    /// Ends the effect early and raises <see cref="Events.AbilityEffectTerminatedEvent"/>. Does nothing if it has already ended.
    /// </summary>
    void Terminate();
}
