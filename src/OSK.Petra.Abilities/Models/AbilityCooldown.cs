using System;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// How long an ability waits before it can be executed again, and when that wait starts.
/// </summary>
public class AbilityCooldown
{
    /// <summary>
    /// The length of the cooldown. Zero or less means no cooldown.
    /// </summary>
    public TimeSpan Duration { get; init; }

    /// <summary>
    /// When the cooldown starts. Defaults to <see cref="Models.CooldownStartPhase.OnExecutionStart"/>.
    /// </summary>
    public CooldownStartPhase CooldownStartPhase { get; init; }
}
