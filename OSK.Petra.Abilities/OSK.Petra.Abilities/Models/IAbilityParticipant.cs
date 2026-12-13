using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityParticipant
{
    IEnumerable<IEffectModifier> GetEffectModifiers();
}
