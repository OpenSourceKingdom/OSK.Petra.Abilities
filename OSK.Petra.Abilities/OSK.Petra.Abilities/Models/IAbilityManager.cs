using OSK.Petra.Abilities.Events;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityManager: IDisposable
{
    event Action<AbilityUserEvent>? AbilityEvent;

    IAbilityUser User { get; }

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
    /// </list>
    /// </remarks>
    void Refresh();
}
