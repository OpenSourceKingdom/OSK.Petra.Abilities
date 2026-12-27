namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Who an effect is applied to when its ability completes.
/// </summary>
public enum EffectTargeting
{
    /// <summary>
    /// Once to each of the ability's targets that the effect accepts. Without any, the effect isn't applied.
    /// </summary>
    Required,

    /// <summary>
    /// Once to each of the ability's targets that the effect accepts. Without any, the effect is applied once to the user, without a target.
    /// </summary>
    Optional,

    /// <summary>
    /// Once to the user, whatever the ability's targets are. Used for effects like a self-buff.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Also applied when the ability's other effects find no targets. To heal the user only when an enemy is hit, heal the <see cref="IEffectContext.Initiator"/> from the effect that hits the enemy.</item>
    /// <item>The effect's target is the user when it implements <see cref="IAbilityTarget"/>, otherwise there is none.</item>
    /// </list>
    /// </remarks>
    User
}
