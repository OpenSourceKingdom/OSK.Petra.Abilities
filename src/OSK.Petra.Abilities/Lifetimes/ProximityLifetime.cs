using OSK.Petra.Abilities.Models;
using System;

namespace OSK.Petra.Abilities.Lifetimes;

/// <summary>
/// A lifetime that completes once the effect's owner moves further than a set distance from the user that applied it.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Inherit from it and implement <see cref="GetDistance"/> to measure with your engine's own positions.</item>
/// <item>A distance that isn't a number is treated as out of range, so the effect ends rather than lasting forever.</item>
/// <item>When the user applied the effect to itself, such as an effect without a target, the distance is always 0 and the effect behaves like a permanent one.</item>
/// </list>
/// </remarks>
/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxDistance"/> is negative or not a number.</exception>
public abstract class ProximityLifetime(float maxDistance) : IEffectLifetime
{
    #region Variables

    public float MaxDistance { get; } = maxDistance >= 0f
        ? maxDistance
        : throw new ArgumentOutOfRangeException(nameof(maxDistance));

    #endregion

    #region IEffectLifetime

    public bool IsComplete(IEffectContext context)
    {
        var distance = GetDistance(context.Initiator, context.Owner);
        return float.IsNaN(distance) || distance > MaxDistance;
    }

    /// <summary>
    /// The distance as a share of <see cref="MaxDistance"/>, from 0 to 1. Useful for showing how close the effect is to breaking.
    /// </summary>
    public float GetCompletionProgress(IEffectContext context)
    {
        var distance = GetDistance(context.Initiator, context.Owner);
        if (float.IsNaN(distance) || distance >= MaxDistance)
        {
            return 1f;
        }

        return Math.Max(0f, distance / MaxDistance);
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Measures the distance between the user that applied the effect and the effect's owner, in the same units as <see cref="MaxDistance"/>.
    /// </summary>
    /// <param name="initiator">The user whose ability applied the effect.</param>
    /// <param name="owner">The participant that has the effect: the target, or the initiator itself for effects without a target.</param>
    protected abstract float GetDistance(IAbilityUser initiator, IAbilityParticipant owner);

    #endregion
}
