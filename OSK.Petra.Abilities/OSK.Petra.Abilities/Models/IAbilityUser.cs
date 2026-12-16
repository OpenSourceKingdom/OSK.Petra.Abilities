using OSK.Petra.Provisions.Models;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityUser : IAbilityParticipant
{
    ProvisionExpenditureSummary TryExpendProvisions(IAbility ability, IEnumerable<Provision> requiredProvisions, bool commitExpenditure);

    IEnumerable<IAbilityModifier> GetAbilityModifiers();

    IEnumerable<AbilityDetails> GetAbilityDetails();
}
