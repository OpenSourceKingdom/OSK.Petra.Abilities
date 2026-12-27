using OSK.Petra.Abilities.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the ability manager after <see cref="IAbilityManager.Refresh"/> reloads the user's abilities.
/// </summary>
public class AbilitiesRefreshedEvent(IAbilityUser abilityUser, IReadOnlyCollection<IAbility> addedAbilities, IReadOnlyCollection<IAbility> removedAbilities) : AbilityUserEvent(abilityUser)
{
    /// <summary>
    /// Abilities the user gained, which now have handlers.
    /// </summary>
    public IReadOnlyCollection<IAbility> AddedAbilities { get; } = addedAbilities;

    /// <summary>
    /// Abilities the user lost, whose handlers were removed and any executions cancelled.
    /// </summary>
    public IReadOnlyCollection<IAbility> RemovedAbilities { get; } = removedAbilities;
}
