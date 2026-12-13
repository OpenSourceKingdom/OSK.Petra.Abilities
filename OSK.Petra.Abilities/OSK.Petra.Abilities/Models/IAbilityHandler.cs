using OSK.Petra.Provisions.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityHandler
{
    IAbility Ability { get; }

    bool IsDisabled { get; }

    ProvisionExpenditureSummary ValidateProvisions();

    AbilityExecutionResult Execute(IEnumerable<IAbilityTarget> targets);

    void CancelExecution();
}