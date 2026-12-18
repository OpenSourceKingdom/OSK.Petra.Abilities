using OSK.Petra.Abilities.Events;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Holds one user's abilities and reports everything that happens to them.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Get one from <see cref="Ports.IAbilitySystem.AddUser"/>. Each user has a single manager.</item>
/// <item>Disposing it stops every execution without raising events and removes it from the system. It doesn't touch the user's effect manager.</item>
/// </list>
/// </remarks>
public interface IAbilityManager : IDisposable
{
    /// <summary>
    /// Raised for everything that happens to the user's abilities: executions, cooldowns, blocks, refreshes and the effects they apply.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Events about tracked effects after they land, such as expiring or stacking, are raised on the owner's <see cref="IEffectManager.EffectEvent"/> instead.</item>
    /// </list>
    /// </remarks>
    event Action<AbilityUserEvent>? AbilityEvent;

    IAbilityUser User { get; }

    /// <summary>
    /// A handler for each ability the user has.
    /// </summary>
    IReadOnlyCollection<IAbilityHandler> Handlers { get; }

    bool TryGetHandler(Guid abilityId, [NotNullWhen(true)] out IAbilityHandler? handler);

    /// <summary>
    /// Reloads the user's abilities from <see cref="IAbilityUser.GetAbilityDetails"/>.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Abilities the user still has keep their running cooldown and execution. New details apply from the next execution.</item>
    /// <item>Handlers for removed abilities are cancelled and return <see cref="AbilityExecutionStatusCode.AbilityUnavailable"/> from then on.</item>
    /// <item>Raises <see cref="AbilitiesRefreshedEvent"/> with the added and removed abilities.</item>
    /// </list>
    /// </remarks>
    /// <exception cref="ObjectDisposedException">The manager has been disposed.</exception>
    /// <exception cref="InvalidOperationException">An entry has no ability or effect, or has effects that require a target but no target provider.</exception>
    void Refresh();
}
