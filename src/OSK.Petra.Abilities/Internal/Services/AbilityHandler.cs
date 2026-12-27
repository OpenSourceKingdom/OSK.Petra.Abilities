using OSK.Petra.Abilities.Events;
using OSK.Petra.Abilities.Internal.Models;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Probabilities.Ports;
using OSK.Petra.Provisions.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OSK.Petra.Abilities.Internal.Services;

internal class AbilityHandler(AbilityManager manager, AbilityDetails details, IProbabilityRoller probabilityRoller, IServiceProvider serviceProvider)
    : IAbilityHandler
{
    #region Variables

    private readonly HashSet<EffectHandler> _activeEffects = [];
    // The active effects that hold up the next execution, which only OnEffectEnd cooldowns do
    private readonly HashSet<EffectHandler> _awaitedEffects = [];
    private PendingExecution? _pendingExecution;
    private TimeSpan _remainingCooldown = TimeSpan.Zero;
    private TimeSpan _cooldownDuration = TimeSpan.Zero;
    private AbilityCooldown? _effectEndCooldown;
    private IReadOnlyCollection<AbilityBlocker> _blockers = [];
    private bool _removed;

    private IAbilityUser User => manager.User;

    #endregion

    #region IAbilityHandler

    public IAbility Ability => details.Ability;

    public bool IsDisabled => _removed || Ability.IsPassive;

    public bool IsReady => !IsDisabled && !IsExecuting && !WaitingOnEffects && _remainingCooldown <= TimeSpan.Zero && _blockers.Count is 0;

    public bool IsExecuting => _pendingExecution is not null;

    public IAbilityExecution? CurrentExecution => _pendingExecution;

    public IAbilityTargetProvider? TargetProvider => _pendingExecution is null ? details.TargetProvider : _pendingExecution.TargetProvider;

    public TimerState? ExecutionTimer => _pendingExecution is null or { IsAwaitingTargets: true }
        ? null
        : new TimerState(_pendingExecution.ExecutionTime, _pendingExecution.TimeRemaining);

    public TimerState? ActiveTimer
    {
        get
        {
            TimerState? longestTimer = null;
            foreach (var effect in _awaitedEffects)
            {
                if (effect.Timer is not { } timer)
                {
                    return null;
                }
                if (longestTimer is null || timer.TimeRemaining > longestTimer.Value.TimeRemaining)
                {
                    longestTimer = timer;
                }
            }

            return longestTimer;
        }
    }

    public TimerState? CooldownTimer => _remainingCooldown > TimeSpan.Zero ? new TimerState(_cooldownDuration, _remainingCooldown) : null;

    public IReadOnlyCollection<IEffectHandler> ActiveEffects => _activeEffects;

    public bool WaitingOnEffects => _awaitedEffects.Count > 0;

    public IReadOnlyCollection<AbilityBlocker> Blockers => _blockers;

    public ProvisionExpenditureSummary ValidateProvisions()
    {
        var executionDetails = CreateExecutionDetails(includeChanceModifiers: false);
        return User.TryExpendProvisions(Ability, executionDetails.RequiredProvisions, commitExpenditure: false);
    }

    public AbilityExecutionResult Execute(AbilityExecutionOptions? options = null)
    {
        if (!_removed && Ability.IsPassive)
        {
            return CreateResult(AbilityExecutionStatusCode.Disabled);
        }

        return StartExecution(options);
    }

    public void CancelExecution()
    {
        if (_pendingExecution is null)
        {
            return;
        }

        var spentProvisions = _pendingExecution.Details.RequiredProvisions.ToList();
        _pendingExecution = null;
        manager.Raise(new AbilityExecutionCancelledEvent(User, Ability, spentProvisions));
    }

    #endregion

    #region Helpers

    internal void Update(TimeSpan deltaTime)
    {
        if (_remainingCooldown > TimeSpan.Zero)
        {
            _remainingCooldown -= deltaTime;
            if (_remainingCooldown <= TimeSpan.Zero)
            {
                _remainingCooldown = TimeSpan.Zero;
                manager.Raise(new AbilityCooldownEndedEvent(User, Ability));
            }
        }

        if (_pendingExecution is not null)
        {
            // Clamped so the remaining time shown to callers never goes negative while waiting for targets
            var remainingTime = _pendingExecution.TimeRemaining - deltaTime;
            _pendingExecution.TimeRemaining = remainingTime > TimeSpan.Zero ? remainingTime : TimeSpan.Zero;
            AdvanceExecution(_pendingExecution);
        }

        // StartExecution rejects these too, but checking here avoids allocating a discarded result every update
        if (Ability.AllowAutoApply && _pendingExecution is null && _remainingCooldown <= TimeSpan.Zero
            && _blockers.Count is 0 && !WaitingOnEffects)
        {
            StartExecution(null);
        }
    }

    internal void UpdateBlockers(bool raiseEvents)
    {
        var wasBlocked = _blockers.Count > 0;
        _blockers = manager.System.GetBlockers(User, Ability);

        var isBlocked = _blockers.Count > 0;
        if (!raiseEvents || wasBlocked == isBlocked)
        {
            return;
        }

        if (isBlocked)
        {
            manager.Raise(new AbilityBlockedEvent(User, Ability, _blockers));
            if (_pendingExecution?.Details.IsInterruptible ?? false)
            {
                CancelExecution();
            }
        }
        else
        {
            manager.Raise(new AbilityUnblockedEvent(User, Ability));
        }
    }

    internal void OnEffectEnded(EffectHandler effectHandler)
    {
        _activeEffects.Remove(effectHandler);
        if (_awaitedEffects.Remove(effectHandler) && _awaitedEffects.Count is 0 && _effectEndCooldown is not null && !_removed)
        {
            StartEffectEndCooldown();
        }
    }

    internal void UpdateDetails(AbilityDetails abilityDetails)
    {
        details = abilityDetails;
    }

    internal void Remove(bool raiseEvents)
    {
        _removed = true;
        if (raiseEvents)
        {
            CancelExecution();
        }
        else
        {
            _pendingExecution = null;
        }
    }

    private AbilityExecutionResult StartExecution(AbilityExecutionOptions? options)
    {
        // Checks before the execution starts are cheap and raise no events, since auto-applied abilities run them every update
        if (_removed)
        {
            return CreateResult(AbilityExecutionStatusCode.AbilityUnavailable);
        }
        if (_blockers.Count > 0)
        {
            var result = CreateResult(AbilityExecutionStatusCode.Blocked);
            result.BlockingEffects = _blockers;
            return result;
        }
        if (_pendingExecution is not null)
        {
            return CreateResult(AbilityExecutionStatusCode.AlreadyExecuting);
        }
        if (_remainingCooldown > TimeSpan.Zero)
        {
            return CreateResult(AbilityExecutionStatusCode.CooldownPeriod);
        }
        if (WaitingOnEffects)
        {
            return CreateResult(AbilityExecutionStatusCode.WaitingOnActiveEffects);
        }

        var executionDetails = CreateExecutionDetails(includeChanceModifiers: true);
        var expenditure = User.TryExpendProvisions(Ability, executionDetails.RequiredProvisions, true);
        if (!expenditure.Sufficient)
        {
            return CreateResult(AbilityExecutionStatusCode.InsufficientProvisions, expenditure);
        }

        // Set before any events are raised, so subscribers can read the execution's progress or cancel it
        var execution = new PendingExecution(executionDetails, options?.TargetProvider ?? executionDetails.TargetProvider,
            executionDetails.ExecutionTime ?? TimeSpan.Zero, expenditure);
        _pendingExecution = execution;

        manager.Raise(new AbilityExecutionStartedEvent(User, Ability));
        if (!_removed && executionDetails.Cooldown?.CooldownStartPhase is CooldownStartPhase.OnExecutionStart)
        {
            StartCooldown(executionDetails.Cooldown);
        }

        return _pendingExecution == execution
            ? AdvanceExecution(execution)
            : CreateResult(AbilityExecutionStatusCode.Cancelled, expenditure);
    }

    // Moves an execution forward: it waits for its execution time, then for its target provider to be ready, then completes
    private AbilityExecutionResult AdvanceExecution(PendingExecution execution)
    {
        var expenditure = execution.Expenditure;
        if (execution.TimeRemaining > TimeSpan.Zero)
        {
            return CreateResult(AbilityExecutionStatusCode.DelayedExecution, expenditure);
        }
        if (execution.TargetProvider is { IsReady: false } targetProvider)
        {
            if (!execution.IsAwaitingTargets)
            {
                execution.IsAwaitingTargets = true;
                manager.Raise(new AbilityAwaitingTargetsEvent(User, Ability, targetProvider));
            }

            return CreateResult(AbilityExecutionStatusCode.DelayedExecution, expenditure);
        }

        _pendingExecution = null;
        return CompleteExecution(execution);
    }

    private AbilityExecutionResult CompleteExecution(PendingExecution execution)
    {
        var executionDetails = execution.Details;
        var expenditure = execution.Expenditure;
        var targets = execution.TargetProvider?.GetTargets()?.Where(target => target is not null && target.CanTarget).ToList() ?? [];

        // Who gets each effect is decided before any are applied, so an effect can't change the targets of the next one
        var effectTargets = executionDetails.Effects
            .Select(effect => (Details: effect, Targets: GetEffectTargets(effect.Effect, targets)))
            .ToList();
        if (effectTargets.Count > 0
            && effectTargets.All(effect => effect.Details.Effect.Targeting is EffectTargeting.Required && effect.Targets.Count is 0))
        {
            return FailExecution(AbilityExecutionStatusCode.InvalidTargetSelector, expenditure);
        }

        var cooldownPhase = executionDetails.Cooldown?.CooldownStartPhase;
        if (cooldownPhase is CooldownStartPhase.OnExecutionComplete)
        {
            StartCooldown(executionDetails.Cooldown);
        }

        if (!RollChance(executionDetails.Chance))
        {
            if (cooldownPhase is CooldownStartPhase.OnEffectEnd)
            {
                StartCooldown(executionDetails.Cooldown);
            }

            return FailExecution(AbilityExecutionStatusCode.ChanceFailed, expenditure);
        }

        var awaitEffects = cooldownPhase is CooldownStartPhase.OnEffectEnd;

        // Per-execution chances are rolled once up front so every target gets the same outcome
        var effects = executionDetails.Effects;
        var executionRollFailures = effects
            .Where(effect => effect.ChanceScope is EffectChanceScope.PerExecution && !RollChance(effect.Chance))
            .ToHashSet();
        var affectedTargets = effectTargets.Count is 0
            ? targets
            : targets.Where(target => effectTargets.Any(effect => effect.Targets.Contains(target))).ToList();
        if (affectedTargets.Count is 0)
        {
            manager.Raise(new AbilityAppliedEvent(User, Ability, null));
        }

        foreach (var target in affectedTargets)
        {
            manager.Raise(new AbilityAppliedEvent(User, Ability, target));
            foreach (var (effect, _) in effectTargets.Where(effect => effect.Targets.Contains(target)))
            {
                ExecuteEffect(effect, target, executionRollFailures, awaitEffects);
            }
        }

        foreach (var (effect, _) in effectTargets.Where(effect => effect.Targets.Count is 0))
        {
            switch (effect.Effect.Targeting)
            {
                case EffectTargeting.Optional:
                    ExecuteEffect(effect, null, executionRollFailures, awaitEffects);
                    break;
                case EffectTargeting.User:
                    ExecuteEffect(effect, User as IAbilityTarget, executionRollFailures, awaitEffects);
                    break;
            }
        }

        if (awaitEffects)
        {
            // The cooldown waits for the effects still active, or starts now if they all ended on application
            _effectEndCooldown = executionDetails.Cooldown;
            if (_awaitedEffects.Count is 0)
            {
                StartEffectEndCooldown();
            }
        }

        return CreateResult(AbilityExecutionStatusCode.Applied, expenditure);
    }

    private List<IAbilityTarget> GetEffectTargets(IEffect effect, List<IAbilityTarget> targets)
        => effect.Targeting is EffectTargeting.User ? [] : targets.Where(target => effect.CanApplyTo(User, target)).ToList();

    private void ExecuteEffect(EffectDetails baseEffectDetails, IAbilityTarget? target, HashSet<EffectDetails> executionRollFailures,
        bool awaitEffect)
    {
        var effect = baseEffectDetails.Effect;
        manager.Raise(new AbilityEffectExecutionStartedEvent(User, Ability, effect, target));

        // Effects without a target live on the user, so their tracked lifetimes are held by the user's effect manager
        IAbilityParticipant owner = target is null ? User : target;
        var context = CreateEffectContext(baseEffectDetails, owner, target);

        // Per-execution rolls happened before modifiers ran, so only per-target rolls see modified chances
        var chanceSucceeded = baseEffectDetails.ChanceScope is EffectChanceScope.PerExecution
            ? !executionRollFailures.Contains(baseEffectDetails)
            : RollChance(context.EffectDetails.Chance);
        if (!chanceSucceeded)
        {
            manager.Raise(new AbilityEffectFailedEvent(User, Ability, effect, target, AbilityExecutionStatusCode.ChanceFailed));
            return;
        }

        var effectHandler = manager.System.ApplyEffect(context);
        if (effectHandler is not null)
        {
            TrackEffect(effectHandler, awaitEffect);
        }

        // Raised after tracking, so an effect that a subscriber ends is untracked again
        manager.Raise(new AbilityEffectAppliedEvent(User, Ability, effect, target));
    }

    private void TrackEffect(EffectHandler effectHandler, bool awaitEffect)
    {
        if (_activeEffects.Add(effectHandler))
        {
            effectHandler.AddEndListener(this);
        }
        if (awaitEffect)
        {
            _awaitedEffects.Add(effectHandler);
        }
    }

    private EffectExecutionContext CreateEffectContext(EffectDetails baseEffectDetails, IAbilityParticipant owner, IAbilityTarget? target)
    {
        var context = new EffectExecutionContext(serviceProvider, User, Ability, owner, target, baseEffectDetails.Copy());
        ApplyEffectModifiers(User.GetEffectModifiers(), context);
        if (owner != User)
        {
            ApplyEffectModifiers(owner.GetEffectModifiers(), context);
        }

        return context;
    }

    private void ApplyEffectModifiers(IEnumerable<IEffectModifier>? modifiers, EffectExecutionContext context)
    {
        foreach (var modifier in modifiers ?? [])
        {
            if (modifier.Chance.HasValue && !RollChance(modifier.Chance))
            {
                continue;
            }

            modifier.Modify(context);
        }
    }

    private void StartEffectEndCooldown()
    {
        var cooldown = _effectEndCooldown;
        _effectEndCooldown = null;
        StartCooldown(cooldown);
    }

    private void StartCooldown(AbilityCooldown? cooldown)
    {
        if (cooldown is null || cooldown.Duration <= TimeSpan.Zero)
        {
            return;
        }

        _remainingCooldown = cooldown.Duration;
        _cooldownDuration = cooldown.Duration;
        manager.Raise(new AbilityCooldownStartedEvent(User, Ability, cooldown));
    }

    private AbilityDetails CreateExecutionDetails(bool includeChanceModifiers)
    {
        var executionDetails = details.Copy();
        var context = new AbilityExecutionContext(serviceProvider, executionDetails);

        foreach (var modifier in User.GetAbilityModifiers() ?? [])
        {
            if (modifier.Chance.HasValue && (!includeChanceModifiers || !RollChance(modifier.Chance)))
            {
                continue;
            }

            modifier.Modify(context);
        }

        return executionDetails;
    }

    private bool RollChance(double? chance)
    {
        if (chance is null || chance >= 1)
        {
            return true;
        }
        if (chance <= 0)
        {
            return false;
        }

        return probabilityRoller.Roll(0d, 1d) < chance;
    }

    private AbilityExecutionResult FailExecution(AbilityExecutionStatusCode status, ProvisionExpenditureSummary expenditure)
    {
        manager.Raise(new AbilityFailedEvent(User, Ability, status));
        return CreateResult(status, expenditure);
    }

    private static AbilityExecutionResult CreateResult(AbilityExecutionStatusCode status, ProvisionExpenditureSummary? expenditure = null)
        => new()
        {
            Status = status,
            ExpenditureResult = expenditure ?? ProvisionExpenditureSummary.Empty
        };

    #endregion
}
