using System;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// An effect about to be applied, as seen by an <see cref="IEffectModifier"/>.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Modifiers change <see cref="EffectDetails"/> for this application only, before the effect's chance is rolled.</item>
/// <item>The initiator's modifiers run first, then the owner's when the owner is someone else.</item>
/// <item>Blocks and terminations requested here only happen if the effect lands, and blocks last as long as the effect.</item>
/// </list>
/// </remarks>
public interface IEffectExecutionContext
{
    IServiceProvider Services { get; }

    /// <summary>
    /// A copy of the effect's details for this application only. Changes here don't affect the ability's details.
    /// </summary>
    EffectDetails EffectDetails { get; }

    IAbilityUser Initiator { get; }

    IAbility Ability { get; }

    /// <summary>
    /// The participant whose effect manager will hold the effect: the target, or the initiator for effects without a target.
    /// </summary>
    IAbilityParticipant Owner { get; }

    /// <summary>
    /// The target the effect is being applied to, or null for effects that don't require a target.
    /// </summary>
    IAbilityTarget? Target { get; }

    /// <summary>
    /// Blocks the owner's abilities that match the predicate, for as long as the effect is active, for example so armour can make stuns also silence.
    /// </summary>
    void BlockAbilities(Func<IAbility, bool> predicate);

    /// <summary>
    /// Terminates the owner's other active effects that match the predicate, once the effect lands.
    /// </summary>
    void TerminateEffects(Func<IEffectHandler, bool> predicate);
}
