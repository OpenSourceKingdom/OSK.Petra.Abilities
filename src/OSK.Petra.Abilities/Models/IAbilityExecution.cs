using System;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// The progress of an execution that has started but not completed, for showing cast bars and timers.
/// </summary>
public interface IAbilityExecution
{
    /// <summary>
    /// The total time the execution takes, after modifiers.
    /// </summary>
    TimeSpan ExecutionTime { get; }

    /// <summary>
    /// The execution time left, or <see cref="TimeSpan.Zero"/> once it has passed.
    /// </summary>
    TimeSpan RemainingTime { get; }

    /// <summary>
    /// Whether the execution time has passed and the execution is waiting for its target provider to be ready.
    /// </summary>
    bool IsAwaitingTargets { get; }
}
