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

    private PendingExecution? _pendingExecution;
    private TimeSpan _remainingCooldown = TimeSpan.Zero;
    private bool _removed;

    private IAbilityUser User => manager.User;

    #endregion

    #region IAbilityHandler

    public IAbility Ability => details.Ability;

    public bool IsDisabled => _removed || Ability.IsPassive;

    public bool IsExecuting => _pendingExecution is not null;

    public IAbilityExecution? CurrentExecution => _pendingExecution;

    public TimeSpan RemainingCooldown => _remainingCooldown;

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
        if (Ability.AllowAutoApply && _pendingExecution is null && _remainingCooldown <= TimeSpan.Zero)
        {
            StartExecution(null);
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
        if (_pendingExecution is not null)
        {
            return CreateResult(AbilityExecutionStatusCode.AlreadyExecuting);
        }
        if (_remainingCooldown > TimeSpan.Zero)
        {
            return CreateResult(AbilityExecutionStatusCode.CooldownPeriod);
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

        // OnEffectEnd cooldowns aren't started, since effects aren't tracked over time yet
        if (executionDetails.Cooldown?.CooldownStartPhase is CooldownStartPhase.OnExecutionComplete)
        {
            StartCooldown(executionDetails.Cooldown);
        }

        if (!RollChance(executionDetails.Chance))
        {
            return FailExecution(AbilityExecutionStatusCode.ChanceFailed, expenditure);
        }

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
                ExecuteEffect(effect, target, executionRollFailures);
            }
        }

        foreach (var effect in effects.Where(effect => !effect.Effect.RequiresTarget))
        {
            ExecuteEffect(effect, null, executionRollFailures);
        }

        return CreateResult(AbilityExecutionStatusCode.Applied, expenditure);
    }

    private void ExecuteEffect(EffectDetails effectDetails, IAbilityTarget? target, HashSet<EffectDetails> executionRollFailures)
    {
        var effect = effectDetails.Effect;
        manager.Raise(new AbilityEffectExecutionStartedEvent(User, Ability, effect, target));

        var chanceSucceeded = effectDetails.ChanceScope is EffectChanceScope.PerExecution
            ? !executionRollFailures.Contains(effectDetails)
            : RollChance(effectDetails.Chance);
        if (!chanceSucceeded)
        {
            manager.Raise(new AbilityEffectFailedEvent(User, Ability, effect, target, AbilityExecutionStatusCode.ChanceFailed));
            return;
        }

        effect.Apply(new EffectContext(serviceProvider, User, effect, target));
        manager.Raise(new AbilityEffectAppliedEvent(User, Ability, effect, target));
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
