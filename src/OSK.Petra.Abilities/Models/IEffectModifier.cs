namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Changes an effect's details for a single application, for example making a burn last longer or a stun shorter.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Modifiers come from <see cref="IAbilityParticipant.GetEffectModifiers"/>: the initiator's run first, then the owner's.</item>
/// <item>They run before the effect's chance is rolled, so they can change it.</item>
/// </list>
/// </remarks>
public interface IEffectModifier
{
    /// <summary>
    /// The chance, from 0 to 1, that the modifier applies. Null always applies.
    /// </summary>
    double? Chance { get; }

    void Modify(IEffectExecutionContext context);
}
