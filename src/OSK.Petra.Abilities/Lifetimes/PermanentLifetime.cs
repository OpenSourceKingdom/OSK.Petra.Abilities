using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Lifetimes;

/// <summary>
/// A lifetime that never completes. The effect lasts until it's terminated or its owner is removed from the system.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>An ability whose cooldown starts <see cref="CooldownStartPhase.OnEffectEnd"/> stays waiting until a permanent effect it applied is terminated.</item>
/// </list>
/// </remarks>
public class PermanentLifetime : IEffectLifetime
{
    #region IEffectLifetime

    public bool IsComplete(IEffectContext context) => false;

    /// <summary>
    /// Always 0, since the lifetime has no end.
    /// </summary>
    public float GetCompletionProgress(IEffectContext context) => 0f;

    #endregion
}
