namespace OSK.Petra.Abilities.Models;

public enum AbilityExecutionStatusCode
{
    InvalidTargetSelector,
    InsufficientProvisions,
    CooldownPeriod,
    AlreadyExecuting,
    Disabled,
    WaitingOnActiveEffects,
    DelayedExecution,
    Applied
}