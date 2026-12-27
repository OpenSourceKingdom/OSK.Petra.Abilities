using OSK.Petra.Abilities.Lifetimes;
using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.UnitTests._Helpers;

public class TestProximityLifetime(float maxDistance, Func<IAbilityUser, IAbilityParticipant, float> getDistance)
    : ProximityLifetime(maxDistance)
{
    #region ProximityLifetime Overrides

    protected override float GetDistance(IAbilityUser initiator, IAbilityParticipant owner)
        => getDistance(initiator, owner);

    #endregion
}
