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

    EffectDetails EffectDetails { get; }

    IAbilityUser Initiator { get; }

    IAbility Ability { get; }

    IAbilityParticipant Owner { get; }

    IAbilityTarget? Target { get; }

    void BlockAbilities(Func<IAbility, bool> predicate);

    void TerminateEffects(Func<IEffectHandler, bool> predicate);
}
