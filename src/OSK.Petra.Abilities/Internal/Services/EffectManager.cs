using OSK.Petra.Abilities.Events;
using OSK.Petra.Abilities.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace OSK.Petra.Abilities.Internal.Services;

internal class EffectManager(IAbilityParticipant participant, AbilitySystem system) : IEffectManager
{
    #region Variables

    private readonly Dictionary<Guid, EffectHandler> _handlers = [];
    private bool _disposed;

    #endregion

    #region IEffectManager

    public event Action<AbilityEffectEvent>? EffectEvent;

    public IAbilityParticipant Participant => participant;

    public IReadOnlyCollection<IEffectHandler> Handlers => _handlers.Values;

    public bool TryGetHandler(Guid effectId, [NotNullWhen(true)] out IEffectHandler? handler)
    {
        if (_handlers.TryGetValue(effectId, out var effectHandler))
        {
            handler = effectHandler;
            return true;
        }

        handler = null;
        return false;
    }

    public bool Terminate(Guid effectId)
    {
        if (!_handlers.TryGetValue(effectId, out var handler))
        {
            return false;
        }

        handler.Terminate();
        return true;
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var handler in _handlers.Values.ToList())
        {
            handler.End(expired: false, raiseEvents: false);
        }

        _handlers.Clear();
        system.RemoveEffectManager(this);
        system.RefreshBlockers(participant);
    }

    #endregion

    #region Helpers

    internal bool TryGetEffectHandler(Guid effectId, [NotNullWhen(true)] out EffectHandler? handler)
        => _handlers.TryGetValue(effectId, out handler);

    internal void Add(EffectHandler handler)
    {
        _handlers[handler.Effect.Id] = handler;
        handler.Attach(this);
        Raise(new AbilityEffectAppliedEvent(handler.Initiator, handler.Ability, handler.Effect, handler.Target));

        if (handler.HasBlocks)
        {
            NotifyBlocksChanged();
        }
    }

    internal void RemoveHandler(EffectHandler handler)
    {
        if (_handlers.TryGetValue(handler.Effect.Id, out var current) && current == handler)
        {
            _handlers.Remove(handler.Effect.Id);
        }
    }

    internal void Update(TimeSpan deltaTime)
    {
        // Effects can terminate other effects while running, so the handlers are copied first
        foreach (var handler in _handlers.Values.ToList())
        {
            handler.Update(deltaTime);
        }
    }

    internal void TerminateWhere(Func<IEffectHandler, bool> predicate, EffectHandler? excluded)
    {
        foreach (var handler in _handlers.Values.Where(handler => handler != excluded && predicate(handler)).ToList())
        {
            handler.Terminate();
        }
    }

    internal IReadOnlyCollection<AbilityBlocker> GetBlockers(IAbility ability)
    {
        List<AbilityBlocker>? blockers = null;
        foreach (var handler in _handlers.Values)
        {
            if (handler.Blocks(ability))
            {
                (blockers ??= []).Add(handler.Blocker);
            }
        }

        return blockers ?? (IReadOnlyCollection<AbilityBlocker>)[];
    }

    internal void NotifyBlocksChanged()
    {
        system.RefreshBlockers(participant);
    }

    internal void Raise(AbilityEffectEvent effectEvent)
    {
        EffectEvent?.Invoke(effectEvent);
    }

    #endregion
}
