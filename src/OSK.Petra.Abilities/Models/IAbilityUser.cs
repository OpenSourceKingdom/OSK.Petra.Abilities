using OSK.Petra.Provisions.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// A participant that has abilities and executes them, such as a player character or a unit.
/// </summary>
public interface IAbilityUser : IAbilityParticipant
{
    /// <summary>
    /// Checks, and optionally spends, the provisions an ability costs.
    /// </summary>
    /// <param name="ability">The ability being paid for.</param>
    /// <param name="requiredProvisions">The cost after ability modifiers.</param>
    /// <param name="commitExpenditure">
    /// Whether to spend the provisions. When <see langword="false"/>, the user only reports whether it could afford them.
    /// </param>
    /// <returns>The outcome. When it isn't sufficient, nothing should have been spent.</returns>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Called with <paramref name="commitExpenditure"/> set when an execution starts, which is the only time provisions are spent.</item>
    /// </list>
    /// </remarks>
    ProvisionExpenditureSummary TryExpendProvisions(IAbility ability, IEnumerable<Provision> requiredProvisions, bool commitExpenditure);

    /// <summary>
    /// The modifiers this user applies to its ability executions.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Called on every execution, so the result can reflect the user's current equipment and state.</item>
    /// </list>
    /// </remarks>
    IEnumerable<IAbilityModifier> GetAbilityModifiers();

    /// <summary>
    /// The abilities this user has, with their values for this user.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Read when the user is added and on each <see cref="IAbilityManager.Refresh"/>, so call refresh when the user gains or loses abilities or their details change.</item>
    /// <item>Every entry needs an <see cref="AbilityDetails.Ability"/>, and a <see cref="AbilityDetails.TargetProvider"/> if any of its effects require a target. Otherwise adding or refreshing throws.</item>
    /// </list>
    /// </remarks>
    IEnumerable<AbilityDetails> GetAbilityDetails();
}
