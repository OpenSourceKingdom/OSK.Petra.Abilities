using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Ports;

/// <summary>
/// Measures the distance between two participants, using the game's own positions.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Implemented by the game and registered in the service container. It's needed only by <see cref="Lifetimes.ProximityLifetime"/>.</item>
/// <item>The units are up to the game, as long as they match the distances given to the lifetimes.</item>
/// </list>
/// </remarks>
public interface IParticipantDistanceCalculator
{
    float GetDistance(IAbilityParticipant from, IAbilityParticipant to);
}
