using OSK.Hexagonal.MetaData;
using OSK.Petra.Abilities.Models;
using System;
using System.Diagnostics.CodeAnalysis;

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
    /// Adds a user to the system, creating an ability manager loaded with the user's abilities.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Adding a user that's already added returns its existing manager.</item>
    /// <item>To look up a manager without adding the user, use <see cref="TryGetAbilityManager"/>.</item>
    /// <item>Call <see cref="RemoveParticipant"/> once the user is gone.</item>
    /// </list>
    /// </remarks>
    /// <returns>The user's ability manager.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is null.</exception>
    /// <exception cref="InvalidOperationException">The user's ability details are invalid. See <see cref="IAbilityManager.Refresh"/>.</exception>
    IAbilityManager AddUser(IAbilityUser user);

    /// <summary>
    /// Adds a participant to the system as a target for effects, creating an effect manager for it.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Adding a participant that already has an effect manager returns the existing one.</item>
    /// <item>Effect managers are also created the first time a tracked effect lands on a participant, so calling this is only needed to subscribe to events early.</item>
    /// <item>To look up a manager without adding the participant, use <see cref="TryGetEffectManager"/>.</item>
    /// <item>Call <see cref="RemoveParticipant"/> once the participant is gone.</item>
    /// </list>
    /// </remarks>
    /// <returns>The participant's effect manager.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="participant"/> is null.</exception>
    IEffectManager AddTarget(IAbilityParticipant participant);

    /// <summary>
    /// Gets a user's ability manager if the user has been added, without creating one.
    /// </summary>
    /// <returns>Whether the user has an ability manager.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is null.</exception>
    bool TryGetAbilityManager(IAbilityUser user, [NotNullWhen(true)] out IAbilityManager? manager);

    /// <summary>
    /// Gets a participant's effect manager if it has one, without creating it.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>A participant has no effect manager until a tracked effect lands on it or <see cref="AddTarget"/> is called, so no manager means no active effects.</item>
    /// <item>To subscribe to events before the first effect lands, use <see cref="AddTarget"/> instead.</item>
    /// </list>
    /// </remarks>
    /// <returns>Whether the participant has an effect manager.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="participant"/> is null.</exception>
    bool TryGetEffectManager(IAbilityParticipant participant, [NotNullWhen(true)] out IEffectManager? manager);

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
