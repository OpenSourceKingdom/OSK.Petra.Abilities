using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityUser
{
    IEnumerable<IAbilityModifier> GetAbilityModifiers();

    IEnumerable<AbilityDetails> GetAbilities();
}
