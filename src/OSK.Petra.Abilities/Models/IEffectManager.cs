using OSK.Petra.Abilities.Events;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Tracks the active effects on one participant.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Raises applied, stack changed, refreshed, expired and terminated events for tracked effects. Instant effects aren't tracked and raise no events here.</item>
/// <item>Disposing ends every effect, calling <see cref="IEffect.Remove"/> but raising no events, and removes the manager from the system.</item>
/// <item>Get one from <see cref="Ports.IAbilitySystem.AddTarget"/>. Each participant has a single manager.</item>
/// </list>
/// </remarks>
public interface IEffectManager : IDisposable
{
    /// <summary>
    /// Raised when a tracked effect is applied, changes stacks, is refreshed, expires or is terminated.
    /// </summary>
    event Action<AbilityEffectEvent>? EffectEvent;

    IAbilityParticipant Participant { get; }

    /// <summary>
    /// A handler for each of the participant's active effects, one per effect id.
    /// </summary>
    IReadOnlyCollection<IEffectHandler> Handlers { get; }

    bool TryGetHandler(Guid effectId, [NotNullWhen(true)] out IEffectHandler? handler);

    /// <summary>
    /// Terminates the active effect with the id.
    /// </summary>
    /// <returns>Whether an active effect was found and terminated.</returns>
    bool Terminate(Guid effectId);
}
