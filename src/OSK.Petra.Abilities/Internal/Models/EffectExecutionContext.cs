using OSK.Petra.Abilities.Internal.Services;
using OSK.Petra.Abilities.Models;
using System;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Internal.Models;

internal class EffectExecutionContext(IServiceProvider services, IAbilityUser initiator, IAbility ability, IAbilityParticipant owner,
    IAbilityTarget? target, EffectDetails effectDetails) : IEffectExecutionContext
{
    #region Variables

    private List<Func<IAbility, bool>>? _blockPredicates;
    private List<Func<IEffectHandler, bool>>? _terminatePredicates;

    #endregion

    #region IEffectExecutionContext

    public IServiceProvider Services => services;

    public EffectDetails EffectDetails => effectDetails;

    public IAbilityUser Initiator => initiator;

    public IAbility Ability => ability;

    public IAbilityParticipant Owner => owner;

    public IAbilityTarget? Target => target;

    public void BlockAbilities(Func<IAbility, bool> predicate)
    {
        (_blockPredicates ??= []).Add(predicate);
    }

    public void TerminateEffects(Func<IEffectHandler, bool> predicate)
    {
        (_terminatePredicates ??= []).Add(predicate);
    }

    #endregion

    #region Helpers

    // Requests from modifiers are held until the effect lands, since the effect's chance can still fail after they run
    internal void ApplyTo(EffectHandler handler)
    {
        foreach (var predicate in _terminatePredicates ?? [])
        {
            handler.TerminateEffects(predicate);
        }
        foreach (var predicate in _blockPredicates ?? [])
        {
            handler.BlockAbilities(predicate);
        }
    }

    #endregion
}
