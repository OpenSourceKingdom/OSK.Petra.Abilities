using OSK.Petra.Abilities.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the ability manager when an active effect on the user starts blocking an ability that wasn't blocked.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>An interruptible execution in progress is cancelled straight after. See <see cref="AbilityDetails.IsInterruptible"/>.</item>
/// </list>
/// </remarks>
public class AbilityBlockedEvent(IAbilityUser abilityUser, IAbility ability, IReadOnlyCollection<AbilityBlocker> blockers) : AbilityEvent(abilityUser, ability)
{
    /// <summary>
    /// The effects blocking the ability.
    /// </summary>
    public IReadOnlyCollection<AbilityBlocker> Blockers { get; } = blockers;
}
