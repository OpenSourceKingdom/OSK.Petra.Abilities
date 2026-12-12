using System;
using System.Collections.Generic;
using System.Text;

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