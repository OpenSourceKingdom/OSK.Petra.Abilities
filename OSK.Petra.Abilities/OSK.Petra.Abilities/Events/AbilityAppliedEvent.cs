using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public class AbilityAppliedEvent(IAbilityUser abilityUser, IAbility ability, IAbilityTarget? target) : AbilityEvent(abilityUser, ability)
{
    public IAbilityTarget? Target { get; } = target;
}
