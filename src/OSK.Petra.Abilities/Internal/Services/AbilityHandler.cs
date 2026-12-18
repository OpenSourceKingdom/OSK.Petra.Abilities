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
    private PendingExecution? _pendingExecution;
    private TimeSpan _remainingCooldown = TimeSpan.Zero;
    private AbilityCooldown? _effectEndCooldown;
    private IReadOnlyCollection<AbilityBlocker> _blockers = [];
    private bool _removed;

    private IAbilityUser User => manager.User;

    #endregion

    #region IAbilityHandler

    public IAbility Ability => details.Ability;

    public bool IsDisabled => _removed || Ability.IsPassive;

    public bool IsExecuting => _pendingExecution is not null;

    public IAbilityExecution? CurrentExecution => _pendingExecution;

    public TimeSpan RemainingCooldown => _remainingCooldown;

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
            var remainingTime = _pendingExecution.RemainingTime - deltaTime;
            _pendingExecution.RemainingTime = remainingTime > TimeSpan.Zero ? remainingTime : TimeSpan.Zero;
            AdvanceExecution(_pendingExecution);
        }

        // StartExecution rejects these too, but checking here avoids allocating a discarded result every update
        if (Ability.AllowAutoApply && _pendingExecution is null && _remainingCooldown <= TimeSpan.Zero
            && _blockers.Count is 0 && _activeEffects.Count is 0)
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
        if (_activeEffects.Remove(effectHandler) && _activeEffects.Count is 0 && _effectEndCooldown is not null && !_removed)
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
        if (_activeEffects.Count > 0)
        {
            return CreateResult(AbilityExecutionStatusCode.WaitingOnActiveEffects);
        }

        var executionDetails = CreateExecutionDetails(includeChanceModifiers: true);
        var expenditure = User.TryExpendProvisions(Ability, executionDetails.RequiredProvisions, true);
        if (!expenditure.Sufficient)
        {
            return CreateResult(AbilityExecutionStatusCode.InsufficientProvisions, expenditure);
        }

        manager.Raise(new AbilityExecutionStartedEvent(User, Ability));
        if (executionDetails.Cooldown?.CooldownStartPhase is CooldownStartPhase.OnExecutionStart)
        {
            StartCooldown(executionDetails.Cooldown);
        }

        var execution = new PendingExecution(executionDetails, options?.TargetProvider ?? executionDetails.TargetProvider,
            executionDetails.ExecutionTime ?? TimeSpan.Zero, expenditure);
        return AdvanceExecution(execution);
    }

    // Moves an execution forward: it waits for its execution time, then for its target provider to be ready, then completes
    private AbilityExecutionResult AdvanceExecution(PendingExecution execution)
    {
        var expenditure = execution.Expenditure;
        if (execution.RemainingTime > TimeSpan.Zero)
        {
            _pendingExecution = execution;
            return CreateResult(AbilityExecutionStatusCode.DelayedExecution, expenditure);
        }
        if (execution.TargetProvider is { IsReady: false } targetProvider)
        {
            _pendingExecution = execution;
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
        if (executionDetails.RequiresTarget && targets.Count is 0)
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

        var trackEffects = cooldownPhase is CooldownStartPhase.OnEffectEnd;

        // Per-execution chances are rolled once up front so every target gets the same outcome
        var effects = executionDetails.Effects;
        var executionRollFailures = effects
            .Where(effect => effect.ChanceScope is EffectChanceScope.PerExecution && !RollChance(effect.Chance))
            .ToHashSet();
        if (targets.Count is 0)
        {
            manager.Raise(new AbilityAppliedEvent(User, Ability, null));
        }

        foreach (var target in targets)
        {
            manager.Raise(new AbilityAppliedEvent(User, Ability, target));
            foreach (var effect in effects.Where(effect => effect.Effect.RequiresTarget))
            {
                ExecuteEffect(effect, target, executionRollFailures, trackEffects);
            }
        }

        foreach (var effect in effects.Where(effect => !effect.Effect.RequiresTarget))
        {
            ExecuteEffect(effect, null, executionRollFailures, trackEffects);
        }

        if (trackEffects)
        {
            // The cooldown waits for the effects still active, or starts now if they all ended on application
            _effectEndCooldown = executionDetails.Cooldown;
            if (_activeEffects.Count is 0)
            {
                StartEffectEndCooldown();
            }
        }

        return CreateResult(AbilityExecutionStatusCode.Applied, expenditure);
    }

    private void ExecuteEffect(EffectDetails baseEffectDetails, IAbilityTarget? target, HashSet<EffectDetails> executionRollFailures,
        bool trackEffect)
    {
        var effect = baseEffectDetails.Effect;
        manager.Raise(new AbilityEffectExecutionStartedEvent(User, Ability, effect, target));

        // Targetless effects live on the user, so their tracked lifetimes are held by the user's effect manager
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
        manager.Raise(new AbilityEffectAppliedEvent(User, Ability, effect, target));

        if (trackEffect && effectHandler is not null && _activeEffects.Add(effectHandler))
        {
            effectHandler.AddEndListener(this);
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
