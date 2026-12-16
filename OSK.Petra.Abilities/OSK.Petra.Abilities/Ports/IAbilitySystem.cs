using OSK.Petra.Abilities.Models;
using System;

namespace OSK.Petra.Abilities.Ports;

public interface IAbilitySystem
{
    /// <summary>
    /// Advances every effect manager, then every ability manager.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Effects update first, so an effect applied during this update starts counting from the next one.</item>
    /// </list>
    /// </remarks>
    void Update(TimeSpan deltaTime);

    IAbilityManager AddUser(IAbilityUser user);

    /// <summary>
    /// Gets the effect manager for a participant, creating it if needed.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Effect managers are also created the first time a tracked effect lands on a participant, so calling this is only needed to subscribe to events early.</item>
    /// <item>Call <see cref="RemoveParticipant"/> once the participant is gone.</item>
    /// </list>
    /// </remarks>
    IEffectManager AddTarget(IAbilityParticipant participant);

    /// <summary>
    /// Removes every manager the system holds for a participant, for when the entity is gone.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The participant's ability and effect managers are disposed, so executions stop and effects end without raising events.</item>
    /// <item>A participant with no managers is ignored.</item>
    /// </list>
    /// </remarks>
    void RemoveParticipant(IAbilityParticipant participant);
}
