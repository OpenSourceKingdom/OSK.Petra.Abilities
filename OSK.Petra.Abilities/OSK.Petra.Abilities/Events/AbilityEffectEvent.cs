using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public abstract class AbilityEffectEvent(IAbilityUser abilityUser, IAbility ability, IEffect effect, IAbilityTarget? target) : AbilityEvent(abilityUser, ability)
{
    public IEffect Effect { get; } = effect;

    public IAbilityTarget? Target { get; } = target;
}
