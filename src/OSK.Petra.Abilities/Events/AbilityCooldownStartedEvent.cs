using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the ability manager when an ability's cooldown starts, at its <see cref="AbilityCooldown.CooldownStartPhase"/>.
/// </summary>
public class AbilityCooldownStartedEvent(IAbilityUser abilityUser, IAbility ability, AbilityCooldown cooldown) : AbilityEvent(abilityUser, ability)
{
    /// <summary>
    /// The cooldown that started, after ability modifiers.
    /// </summary>
    public AbilityCooldown Cooldown { get; } = cooldown;
}
