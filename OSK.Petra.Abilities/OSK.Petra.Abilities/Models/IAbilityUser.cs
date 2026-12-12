using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityUser
{
    IEnumerable<IAbilityModifier> GetAbilityModifiers();

    IEnumerable<AbilityInformation> GetAbilities();
}
