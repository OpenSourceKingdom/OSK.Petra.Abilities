using OSK.Petra.Provisions.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityHandler: IDisposable
{
    IAbility Ability { get; }

    bool IsDisabled { get; }

    ProvisionExpenditureSummary ValidateProvisions();

    AbilityExecutionResult Execute(IEnumerable<IAbilityTarget> targets);

    void CancelExcecution();
}