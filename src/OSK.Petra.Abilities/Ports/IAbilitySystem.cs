using OSK.Hexagonal.MetaData;
using OSK.Petra.Abilities.Models;
using System;

namespace OSK.Petra.Abilities.Ports;

/// <summary>
/// The entry point for abilities and effects. Holds an ability manager for each user and an effect manager for each participant with effects.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Register it with <c>AddAbilitySystem</c> and call <see cref="Update"/> once per frame or tick.</item>
/// <item>The system isn't thread-safe. Call it from the thread that runs the game loop.</item>
/// </list>
/// </remarks>
[HexagonalIntegration(HexagonalIntegrationType.LibraryProvided, HexagonalIntegrationType.ConsumerPointOfEntry)]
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
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaTime"/> is negative.</exception>
    void Update(TimeSpan deltaTime);

    /// <summary>
    /// Gets the ability manager for a user, creating it and loading the user's abilities if needed.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Adding a user that's already added returns its existing manager.</item>
    /// </list>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is null.</exception>
    /// <exception cref="InvalidOperationException">The user's ability details are invalid. See <see cref="IAbilityManager.Refresh"/>.</exception>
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
    /// <exception cref="ArgumentNullException"><paramref name="participant"/> is null.</exception>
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
    /// <exception cref="ArgumentNullException"><paramref name="participant"/> is null.</exception>
    void RemoveParticipant(IAbilityParticipant participant);
}
