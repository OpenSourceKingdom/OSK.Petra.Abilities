using OSK.Petra.Abilities.Events;
using OSK.Petra.Abilities.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OSK.Petra.Abilities.Internal.Services;

// Implements the effect's context too, so running an effect, lifetime or scheduler allocates nothing
internal class EffectHandler(AbilitySystem system, IServiceProvider serviceProvider, IAbilityUser initiator, IAbility ability,
    IAbilityParticipant owner, IAbilityTarget? target, EffectDetails details) : IEffectHandler, IEffectContext
{
    #region Variables

    private EffectManager? _manager;
    private List<Func<IAbility, bool>>? _blockPredicates;
    private List<AbilityHandler>? _endListeners;
    private AbilityBlocker? _blocker;

    #endregion

    #region IEffectHandler

    public IEffect Effect => details.Effect;

    public EffectDetails Details => details;

    public IAbilityUser Initiator => initiator;

    public IAbility Ability => ability;

    public IAbilityParticipant Owner => owner;

    public IAbilityTarget? Target => target;

    public ulong StackCount { get; private set; } = 1;

    public TimeSpan Runtime { get; private set; }

    public float Progress => details.Lifetime?.GetCompletionProgress(this) ?? 1f;

    public TimerState? Timer => details.Lifetime?.GetTimer(this);

    public void Terminate()
    {
        End(expired: false, raiseEvents: true);
    }

    #endregion

    #region IEffectContext

    public IServiceProvider Services => serviceProvider;

    public IEffect AppliedEffect => details.Effect;

    public ulong ExecutionCount { get; private set; }

    public void BlockAbilities(Func<IAbility, bool> predicate)
    {
        if (HasEnded)
        {
            return;
        }

        (_blockPredicates ??= []).Add(predicate);
        _manager?.NotifyBlocksChanged();
    }

    public void TerminateEffects(Func<IEffectHandler, bool> predicate)
    {
        system.TerminateEffects(owner, predicate, this);
    }

    #endregion

    #region Helpers

    internal bool HasEnded { get; private set; }

    internal bool HasBlocks => _blockPredicates?.Count > 0;

    internal AbilityBlocker Blocker => _blocker ??= new AbilityBlocker(this);

    internal void Start()
    {
        // An instant effect has no lifetime to outlast its first run, so it runs before ending.
        // Lasting effects check their lifetime first, so a lifetime that's already complete runs nothing.
        if (details.Lifetime is null)
        {
            RunSchedule();
            CheckLifetime();
            return;
        }

        CheckLifetime();
        RunSchedule();
    }

    internal void Update(TimeSpan deltaTime)
    {
        if (HasEnded)
        {
            return;
        }

        Runtime += deltaTime;
        CheckLifetime();
        RunSchedule();
    }

    internal void Attach(EffectManager manager)
    {
        _manager = manager;
    }

    internal void AddStack()
    {
        var maxStacks = details.MaxStacks is > 1 ? (ulong)details.MaxStacks.Value : 1UL;
        if (StackCount < maxStacks)
        {
            var previousStackCount = StackCount;
            StackCount++;
            _manager?.Raise(new AbilityEffectStackChangedEvent(initiator, ability, Effect, target, previousStackCount, StackCount));
        }
        if (Effect.StackIncrementBehavior is EffectStackIncrementBehavior.AddWithLifetimeRefresh)
        {
            Restart();
            _manager?.Raise(new AbilityEffectRefreshedEvent(initiator, ability, Effect, target));
        }
    }

    internal void AddEndListener(AbilityHandler listener)
    {
        (_endListeners ??= []).Add(listener);
    }

    internal bool Blocks(IAbility blockedAbility)
        => !HasEnded && (_blockPredicates?.Any(predicate => predicate(blockedAbility)) ?? false);

    internal void End(bool expired, bool raiseEvents)
    {
        if (HasEnded)
        {
            return;
        }

        HasEnded = true;
        Effect.Remove(this);

        if (_manager is not null)
        {
            _manager.RemoveHandler(this);
            if (raiseEvents)
            {
                _manager.Raise(expired
                    ? new AbilityEffectExpiredEvent(initiator, ability, Effect, target)
                    : new AbilityEffectTerminatedEvent(initiator, ability, Effect, target));
                if (HasBlocks)
                {
                    _manager.NotifyBlocksChanged();
                }
            }
        }

        foreach (var listener in _endListeners ?? [])
        {
            listener.OnEffectEnded(this);
        }
    }

    private void RunSchedule()
    {
        while (!HasEnded && ShouldExecute())
        {
            Effect.Apply(this);
            ExecutionCount++;
        }
    }

    private bool ShouldExecute()
        => details.Scheduler?.ShouldExecute(this) ?? ExecutionCount is 0;

    private void CheckLifetime()
    {
        if (HasEnded || !(details.Lifetime?.IsComplete(this) ?? true))
        {
            return;
        }

        if (Effect.StackReductionBehavior is EffectStackReductionBehavior.Single && StackCount > 1)
        {
            var previousStackCount = StackCount;
            StackCount--;
            Restart();
            _manager?.Raise(new AbilityEffectStackChangedEvent(initiator, ability, Effect, target, previousStackCount, StackCount));
            return;
        }

        End(expired: true, raiseEvents: true);
    }

    private void Restart()
    {
        Runtime = TimeSpan.Zero;
        ExecutionCount = 0;
    }

    #endregion
}
