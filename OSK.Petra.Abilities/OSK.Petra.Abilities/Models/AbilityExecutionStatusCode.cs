namespace OSK.Petra.Abilities.Models;

public enum AbilityExecutionStatusCode
{
    None,
    InvalidTargetSelector,
    InsufficientProvisions,
    CooldownPeriod,
    AlreadyExecuting,
    Disabled,
    AbilityUnavailable,
    Blocked,
    ChanceFailed,
    Cancelled,
    WaitingOnActiveEffects,
    DelayedExecution,
    Applied
}