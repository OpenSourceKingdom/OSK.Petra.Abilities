using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Abilities.Ports;
using System;

namespace OSK.Petra.Abilities.Lifetimes;

/// <summary>
/// A lifetime that completes once the effect's owner moves further than a set distance from the user that applied it.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Distances come from the <see cref="IParticipantDistanceCalculator"/> registered in the service container. An <see cref="InvalidOperationException"/> is thrown on the first check if none is registered.</item>
/// <item>A distance that isn't a number is treated as out of range, so the effect ends rather than lasting forever.</item>
/// <item>When the user applied the effect to itself, such as a targetless effect, the distance is always 0 and the effect behaves like a permanent one.</item>
/// </list>
/// </remarks>
/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxDistance"/> is negative or not a number.</exception>
public class ProximityLifetime(float maxDistance) : IEffectLifetime
{
    #region Variables

    public float MaxDistance { get; } = maxDistance >= 0f
        ? maxDistance
        : throw new ArgumentOutOfRangeException(nameof(maxDistance));

    #endregion

    #region IEffectLifetime

    public bool IsComplete(IEffectContext context)
    {
        var distance = GetDistance(context);
        return float.IsNaN(distance) || distance > MaxDistance;
    }

    /// <summary>
    /// The distance as a share of <see cref="MaxDistance"/>, from 0 to 1. Useful for showing how close the effect is to breaking.
    /// </summary>
    public float GetCompletionProgress(IEffectContext context)
    {
        var distance = GetDistance(context);
        if (float.IsNaN(distance) || distance >= MaxDistance)
        {
            return 1f;
        }

        return Math.Max(0f, distance / MaxDistance);
    }

    #endregion

    #region Helpers

    private static float GetDistance(IEffectContext context)
        => context.Services.GetRequiredService<IParticipantDistanceCalculator>().GetDistance(context.Initiator, context.Owner);

    #endregion
}
