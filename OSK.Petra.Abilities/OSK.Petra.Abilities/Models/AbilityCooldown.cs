using System;

namespace OSK.Petra.Abilities.Models;

public class AbilityCooldown
{
    public TimeSpan Duration { get; init; }

    public CooldownActivationPhase ActivationPhase { get; init; }
}
