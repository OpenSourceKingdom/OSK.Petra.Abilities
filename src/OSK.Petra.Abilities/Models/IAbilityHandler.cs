using OSK.Petra.Provisions.Models;
using System;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Executes one of the user's abilities and tracks its execution, cooldown and blocks.
/// </summary>
public interface IAbilityHandler
{
    IAbility Ability { get; }

    /// <summary>
    /// Whether the ability can't be executed manually, because it's passive or no longer belongs to the user.
    /// </summary>
    bool IsDisabled { get; }

    /// <summary>
    /// Whether an execution has started and is waiting for its execution time to pass or for its targets.
    /// </summary>
    bool IsExecuting { get; }

    /// <summary>
    /// The progress of the execution in flight, or null when the ability isn't executing.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The same instance updates as the execution progresses, so it can be read every frame without allocating.</item>
    /// </list>
    /// </remarks>
    IAbilityExecution? CurrentExecution { get; }

    /// <summary>
    /// The cooldown time left before the ability can be executed again, or <see cref="TimeSpan.Zero"/> when it's ready.
    /// </summary>
    TimeSpan RemainingCooldown { get; }

    /// <summary>
    /// The active effects on the user that block the ability, or empty when it isn't blocked.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item><see cref="Events.AbilityBlockedEvent"/> and <see cref="Events.AbilityUnblockedEvent"/> are raised when this goes from empty to not empty and back.</item>
    /// </list>
    /// </remarks>
    IReadOnlyCollection<AbilityBlocker> Blockers { get; }

    /// <summary>
    /// Checks whether the user can afford the ability, without spending anything.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Only modifiers without a <see cref="IAbilityModifier.Chance"/> are applied, so the check doesn't roll any chances.</item>
    /// </list>
    /// </remarks>
    ProvisionExpenditureSummary ValidateProvisions();

    /// <summary>
    /// Starts an execution of the ability.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Targets are picked once, when the execution completes, by <see cref="AbilityExecutionOptions.TargetProvider"/> or else <see cref="AbilityDetails.TargetProvider"/>.</item>
    /// <item>If the provider isn't <see cref="IAbilityTargetProvider.IsReady"/> when the execution time has passed, the execution waits and raises <see cref="Events.AbilityAwaitingTargetsEvent"/>.</item>
    /// <item>If any effect requires a target and none are found, the execution fails with <see cref="AbilityExecutionStatusCode.InvalidTargetSelector"/> and keeps the spent provisions.</item>
    /// <item>Checks that fail before the execution starts return a status and raise no events. A blocked ability returns <see cref="AbilityExecutionStatusCode.Blocked"/> with its <see cref="AbilityExecutionResult.BlockingEffects"/>.</item>
    /// <item>With an <see cref="CooldownStartPhase.OnEffectEnd"/> cooldown, the ability returns <see cref="AbilityExecutionStatusCode.WaitingOnActiveEffects"/> until the effects from its last execution have ended.</item>
    /// <item>With an execution time or a provider that isn't ready, the result is <see cref="AbilityExecutionStatusCode.DelayedExecution"/> and the outcome is reported by events.</item>
    /// <item>Provisions are spent when the execution starts. A cancelled execution keeps the spend, and <see cref="Events.AbilityExecutionCancelledEvent.SpentProvisions"/> lists them in case the caller wants to refund.</item>
    /// <item>The cooldown starts at its <see cref="AbilityCooldown.CooldownStartPhase"/>, so a cancelled execution only keeps a cooldown that starts with the execution.</item>
    /// <item>A failed <see cref="AbilityDetails.Chance"/> roll keeps the spent provisions and applies no effects.</item>
    /// <item>Each effect then rolls its own <see cref="EffectDetails.Chance"/>, and a failed roll raises <see cref="Events.AbilityEffectFailedEvent"/> without failing the execution.</item>
    /// <item>Effects that land are tracked on the target's effect manager, or on the user's for effects without a target. Instant effects aren't tracked.</item>
    /// </list>
    /// </remarks>
    AbilityExecutionResult Execute(AbilityExecutionOptions? options = null);

    /// <summary>
    /// Stops the execution in progress and raises <see cref="Events.AbilityExecutionCancelledEvent"/>. Does nothing if the ability isn't executing.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The spent provisions aren't refunded. The event lists them so the caller can decide.</item>
    /// </list>
    /// </remarks>
    void CancelExecution();
}
