using OSK.Petra.Abilities.Models;
using System;

namespace OSK.Petra.Abilities.Ports;

public interface IAbilitySystem
{
    void Update(TimeSpan deltaTime);

    IAbilityManager AddUser(IAbilityUser user);

    /// <summary>
    /// Removes every manager the system holds for a participant, for when the entity is gone.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>A user's ability manager is disposed, so its executions stop without raising events.</item>
    /// <item>Effect managers aren't implemented yet, so a participant that is only a target has nothing to remove.</item>
    /// <item>A participant with no managers is ignored.</item>
    /// </list>
    /// </remarks>
    void RemoveParticipant(IAbilityParticipant participant);
}
