using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public class AbilityAwaitingTargetsEvent(IAbilityUser abilityUser, IAbility ability, IAbilityTargetProvider targetProvider) : AbilityEvent(abilityUser, ability)
{
    public IAbilityTargetProvider TargetProvider { get; } = targetProvider;
}
