using System;

namespace OSK.Petra.Abilities.Models;

public class AbilityCooldown
{
    public TimeSpan Duration { get; init; }

    public CooldownStartPhase CooldownStartPhase { get; init; }
}
