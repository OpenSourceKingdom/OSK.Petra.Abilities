using OSK.Petra.Provisions.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public class AbilityExecutionResult
{
    public bool Successful => Status is AbilityExecutionStatusCode.Applied || Status is AbilityExecutionStatusCode.DelayedExecution;

    public AbilityExecutionStatusCode Status { get; set; }

    public ProvisionExpenditureSummary ExpenditureResult { get; set; }

    public IEnumerable<AbilityBlocker> BlockingEffects { get; set; }
}
