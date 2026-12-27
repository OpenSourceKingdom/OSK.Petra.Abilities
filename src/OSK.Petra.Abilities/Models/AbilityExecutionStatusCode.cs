namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Why an execution was applied, delayed or rejected.
/// </summary>
public enum AbilityExecutionStatusCode
{
    /// <summary>
    /// No status has been set.
    /// </summary>
    None,

    /// <summary>
    /// All of the effects require a target, but the target provider returned none that could be targeted and that an effect accepts. The spent provisions are kept.
    /// </summary>
    InvalidTargetSelector,

    /// <summary>
    /// The user couldn't afford the ability, so the execution didn't start.
    /// </summary>
    InsufficientProvisions,

    /// <summary>
    /// The ability is still cooling down.
    /// </summary>
    CooldownPeriod,

    /// <summary>
    /// An execution of the ability is already in progress.
    /// </summary>
    AlreadyExecuting,

    /// <summary>
    /// The ability is passive, so it can't be executed manually.
    /// </summary>
    Disabled,

    /// <summary>
    /// The user no longer has the ability, or its manager was disposed.
    /// </summary>
    AbilityUnavailable,

    /// <summary>
    /// An active effect on the user is blocking the ability. See <see cref="AbilityExecutionResult.BlockingEffects"/>.
    /// </summary>
    Blocked,

    /// <summary>
    /// The ability's or an effect's chance roll failed. The spent provisions are kept.
    /// </summary>
    ChanceFailed,

    /// <summary>
    /// The execution was cancelled while it was starting, by a subscriber to one of its events. The spent provisions are kept.
    /// Later cancellations are only reported by <see cref="Events.AbilityExecutionCancelledEvent"/>.
    /// </summary>
    Cancelled,

    /// <summary>
    /// The ability has an <see cref="CooldownStartPhase.OnEffectEnd"/> cooldown and effects from its last execution are still active.
    /// </summary>
    WaitingOnActiveEffects,

    /// <summary>
    /// The execution started and is waiting for its execution time or its targets. The outcome is reported by events.
    /// </summary>
    DelayedExecution,

    /// <summary>
    /// The execution completed and its effects were applied.
    /// </summary>
    Applied
}
