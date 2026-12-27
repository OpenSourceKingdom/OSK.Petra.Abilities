using OSK.Petra.Provisions.Models;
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
    /// Whether nothing about the ability's state stops it from being executed: it isn't disabled, blocked, executing, on cooldown or waiting on its effects.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The cost isn't checked. Use <see cref="ValidateProvisions"/> to find out whether the user can afford the ability.</item>
    /// <item><see cref="Execute"/> makes the same checks, so there's no need to read this first.</item>
    /// </list>
    /// </remarks>
    bool IsReady { get; }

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
    /// The provider that picks the ability's targets, or null when it has none because its effects don't require a target.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Check its <see cref="IAbilityTargetProvider.IsReady"/> before executing to let the player pick targets before anything is spent.</item>
    /// <item>This is <see cref="AbilityDetails.TargetProvider"/>, except while an execution that was passed <see cref="AbilityExecutionOptions.TargetProvider"/> is in flight, when it's that provider.</item>
    /// <item>Leave calling <see cref="IAbilityTargetProvider.GetTargets"/> to the execution, since a provider can clear its selection when it's read.</item>
    /// <item>Refreshing the ability manager replaces it if the user returns details with a different provider.</item>
    /// </list>
    /// </remarks>
    IAbilityTargetProvider? TargetProvider { get; }

    /// <summary>
    /// The time left on the current execution, or null when the ability isn't executing or is waiting for its targets, since that has no known end.
    /// </summary>
    TimerState? ExecutionTimer { get; }

    /// <summary>
    /// The time left until the effects the ability is waiting on have all ended, or null when it isn't waiting on any or their end isn't known.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>This is the longest timer among the effects. If any of them has no timer, such as a permanent effect, this is null.</item>
    /// <item>When this is null, <see cref="WaitingOnEffects"/> tells an indefinite wait apart from no wait at all.</item>
    /// </list>
    /// </remarks>
    TimerState? ActiveTimer { get; }

    /// <summary>
    /// The time left on the cooldown, or null when the ability isn't on cooldown.
    /// </summary>
    TimerState? CooldownTimer { get; }

    /// <summary>
    /// The effects this ability applied that are still active, on the user or on any target.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Includes effects the ability isn't waiting on, such as a burn that outlasts the cooldown. Use <see cref="WaitingOnEffects"/> to find out whether they hold the ability up.</item>
    /// <item>Includes effects that another ability applied first and this one stacked onto.</item>
    /// </list>
    /// </remarks>
    IReadOnlyCollection<IEffectHandler> ActiveEffects { get; }

    /// <summary>
    /// Whether the ability can't be executed again yet because effects from its last execution are still active.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Only abilities with an <see cref="CooldownStartPhase.OnEffectEnd"/> cooldown wait on their effects. For any other ability this is false, even while its effects are active.</item>
    /// <item>The cooldown starts once the last of the effects ends.</item>
    /// </list>
    /// </remarks>
    bool WaitingOnEffects { get; }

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
    /// <item>If all of the effects require a target and none of them accepts any of the targets, the execution fails with <see cref="AbilityExecutionStatusCode.InvalidTargetSelector"/> and keeps the spent provisions.</item>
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
