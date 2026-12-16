using OSK.Petra.Provisions.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

public class AbilityExecutionResult
{
    public bool Successful => Status is AbilityExecutionStatusCode.Applied || Status is AbilityExecutionStatusCode.DelayedExecution;

    public AbilityExecutionStatusCode Status { get; set; }

    public ProvisionExpenditureSummary ExpenditureResult { get; set; } = ProvisionExpenditureSummary.Empty;

    public IEnumerable<AbilityBlocker> BlockingEffects { get; set; } = [];
}
