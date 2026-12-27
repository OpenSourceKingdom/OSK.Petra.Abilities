using OSK.Petra.Abilities.Models;
using OSK.Petra.Provisions.Models;
using System;

namespace OSK.Petra.Abilities.Internal.Models;

internal class PendingExecution(AbilityDetails details, IAbilityTargetProvider? targetProvider, TimeSpan executionTime,
    ProvisionExpenditureSummary expenditure) : IAbilityExecution
{
    public AbilityDetails Details => details;

    public IAbilityTargetProvider? TargetProvider => targetProvider;

    public ProvisionExpenditureSummary Expenditure => expenditure;

    #region IAbilityExecution

    public TimeSpan ExecutionTime { get; } = executionTime;

    public TimeSpan TimeRemaining { get; set; } = executionTime;

    public bool IsAwaitingTargets { get; set; }

    #endregion
}
