using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// A game object that takes part in abilities, as a user, a target or both.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>The system keys its managers by the participant object, so the same object should be passed every time.</item>
/// <item>Pass the participant to <see cref="Ports.IAbilitySystem.RemoveParticipant"/> once it's gone from the game.</item>
/// </list>
/// </remarks>
public interface IAbilityParticipant
{
    /// <summary>
    /// The modifiers this participant applies to effects.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>As the initiator, they change the effects the participant casts, for example a staff that makes burns last longer.</item>
    /// <item>As the owner, they change the effects the participant receives, for example armour that shortens stuns. They run after the initiator's.</item>
    /// <item>Called each time an effect is applied, so the result can reflect the participant's current equipment and state.</item>
    /// </list>
    /// </remarks>
    IEnumerable<IEffectModifier> GetEffectModifiers();
}
