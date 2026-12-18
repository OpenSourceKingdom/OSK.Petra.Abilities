using OSK.Petra.Provisions.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// The outcome of <see cref="IAbilityHandler.Execute"/>.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>For a <see cref="AbilityExecutionStatusCode.DelayedExecution"/>, the final outcome is reported later by events on <see cref="IAbilityManager.AbilityEvent"/>.</item>
/// </list>
/// </remarks>
public class AbilityExecutionResult
{
    /// <summary>
    /// Whether the execution was applied or has started and is still in progress.
    /// </summary>
    public bool Successful => Status is AbilityExecutionStatusCode.Applied || Status is AbilityExecutionStatusCode.DelayedExecution;

    public AbilityExecutionStatusCode Status { get; set; }

    /// <summary>
    /// What the user was charged, or why it couldn't pay. Empty when the execution was rejected before the cost was checked.
    /// </summary>
    public ProvisionExpenditureSummary ExpenditureResult { get; set; } = ProvisionExpenditureSummary.Empty;

    /// <summary>
    /// The effects blocking the ability when the status is <see cref="AbilityExecutionStatusCode.Blocked"/>, otherwise empty.
    /// </summary>
    public IEnumerable<AbilityBlocker> BlockingEffects { get; set; } = [];
}
