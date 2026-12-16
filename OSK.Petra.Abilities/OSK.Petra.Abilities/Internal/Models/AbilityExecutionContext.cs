using OSK.Petra.Abilities.Models;
using System;

namespace OSK.Petra.Abilities.Internal.Models;

internal class AbilityExecutionContext(IServiceProvider services, AbilityDetails abilityDetails) : IAbilityExecutionContext
{
    #region IAbilityExecutionContext

    public IServiceProvider Services => services;

    public AbilityDetails AbilityDetails => abilityDetails;

    #endregion
}
