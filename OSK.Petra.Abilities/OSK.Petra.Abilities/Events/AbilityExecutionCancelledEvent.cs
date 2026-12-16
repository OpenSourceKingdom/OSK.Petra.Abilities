using OSK.Petra.Abilities.Models;
using OSK.Petra.Provisions.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Events;

public class AbilityExecutionCancelledEvent(IAbilityUser abilityUser, IAbility ability, IReadOnlyCollection<Provision> spentProvisions)
    : AbilityEvent(abilityUser, ability)
{
    /// <summary>
    /// The provisions spent when the execution started, after modifiers were applied.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Nothing is refunded automatically, so the caller decides whether to give any of them back.</item>
    /// </list>
    /// </remarks>
    public IReadOnlyCollection<Provision> SpentProvisions { get; } = spentProvisions;
}
