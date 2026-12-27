using OSK.Petra.Abilities.Internal.Models;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Abilities.Ports;
using OSK.Petra.Probabilities.Ports;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace OSK.Petra.Abilities.Internal.Services;

internal class AbilitySystem(IProbabilityRoller probabilityRoller, IServiceProvider serviceProvider) : IAbilitySystem
{
    #region Variables

    private readonly Dictionary<IAbilityUser, AbilityManager> _managers = [];
    private readonly Dictionary<IAbilityParticipant, EffectManager> _effectManagers = [];

    #endregion

    #region IAbilitySystem

    public IAbilityManager AddUser(IAbilityUser user)
    {
        if (user is null)
        {
            throw new ArgumentNullException(nameof(user));
        }
        if (_managers.TryGetValue(user, out var manager))
        {
            return manager;
        }

        manager = new AbilityManager(user, this, probabilityRoller, serviceProvider);
        _managers[user] = manager;

        return manager;
    }

    public IEffectManager AddTarget(IAbilityParticipant participant)
    {
        if (participant is null)
        {
            throw new ArgumentNullException(nameof(participant));
        }

        return GetOrCreateEffectManager(participant);
    }

    public bool TryGetAbilityManager(IAbilityUser user, [NotNullWhen(true)] out IAbilityManager? manager)
    {
        if (user is null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        manager = _managers.GetValueOrDefault(user);
        return manager is not null;
    }

    public bool TryGetEffectManager(IAbilityParticipant participant, [NotNullWhen(true)] out IEffectManager? manager)
    {
        if (participant is null)
        {
            throw new ArgumentNullException(nameof(participant));
        }

        manager = _effectManagers.GetValueOrDefault(participant);
        return manager is not null;
    }

    public void RemoveParticipant(IAbilityParticipant participant)
    {
        if (participant is null)
        {
            throw new ArgumentNullException(nameof(participant));
        }

        if (participant is IAbilityUser user && _managers.TryGetValue(user, out var manager))
        {
            manager.Dispose();
        }
        if (_effectManagers.TryGetValue(participant, out var effectManager))
        {
            effectManager.Dispose();
        }
    }

    public void Update(TimeSpan deltaTime)
    {
        if (deltaTime < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime));
        }

        // Event subscribers can dispose managers mid-update, so the managers are copied first
        foreach (var effectManager in _effectManagers.Values.ToList())
        {
            effectManager.Update(deltaTime);
        }
        foreach (var manager in _managers.Values.ToList())
        {
            manager.Update(deltaTime);
        }
    }

    #endregion

    #region Helpers

    internal void RemoveManager(AbilityManager manager)
    {
        _managers.Remove(manager.User);
    }

    internal void RemoveEffectManager(EffectManager effectManager)
    {
        _effectManagers.Remove(effectManager.Participant);
    }

    /// <summary>
    /// Applies an effect to its owner, stacking onto the owner's active effect with the same id if there is one.
    /// </summary>
    /// <returns>The effect's handler if it's still active afterwards, or null when it ended straight away.</returns>
    internal EffectHandler? ApplyEffect(EffectExecutionContext context)
    {
        var effectId = context.EffectDetails.Effect.Id;
        if (_effectManagers.TryGetValue(context.Owner, out var effectManager) && effectManager.TryGetEffectHandler(effectId, out var existingHandler))
        {
            context.ApplyTo(existingHandler);
            existingHandler.AddStack();

            return existingHandler.HasEnded ? null : existingHandler;
        }

        var handler = new EffectHandler(this, serviceProvider, context.Initiator, context.Ability, context.Owner, context.Target, context.EffectDetails);
        context.ApplyTo(handler);
        handler.Start();
        if (handler.HasEnded)
        {
            return null;
        }

        // Adding raises an event, and a subscriber can end the effect while handling it
        GetOrCreateEffectManager(context.Owner).Add(handler);
        return handler.HasEnded ? null : handler;
    }

    internal void TerminateEffects(IAbilityParticipant owner, Func<IEffectHandler, bool> predicate, EffectHandler? excluded)
    {
        if (_effectManagers.TryGetValue(owner, out var effectManager))
        {
            effectManager.TerminateWhere(predicate, excluded);
        }
    }

    internal IReadOnlyCollection<AbilityBlocker> GetBlockers(IAbilityUser user, IAbility ability)
        => _effectManagers.TryGetValue(user, out var effectManager) ? effectManager.GetBlockers(ability) : [];

    internal void RefreshBlockers(IAbilityParticipant participant)
    {
        if (participant is IAbilityUser user && _managers.TryGetValue(user, out var manager))
        {
            manager.RefreshBlockers();
        }
    }

    private EffectManager GetOrCreateEffectManager(IAbilityParticipant participant)
    {
        if (!_effectManagers.TryGetValue(participant, out var effectManager))
        {
            effectManager = new EffectManager(participant, this);
            _effectManagers[participant] = effectManager;
        }

        return effectManager;
    }

    #endregion
}
