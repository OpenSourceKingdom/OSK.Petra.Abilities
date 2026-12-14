using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public class AbilityCooldownStartedEvent(IAbilityUser abilityUser, IAbility ability, AbilityCooldown cooldown) : AbilityEvent(abilityUser, ability)
{
    public AbilityCooldown Cooldown { get; } = cooldown;
}
