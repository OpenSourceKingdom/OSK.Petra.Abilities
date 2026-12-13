using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityTargetProvider
{
    IEnumerable<IAbilityTarget> GetTargets();
}
