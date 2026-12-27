using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the owner's effect manager when re-applying a tracked effect restarts its lifetime, through <see cref="EffectStackIncrementBehavior.AddWithLifetimeRefresh"/>.
/// </summary>
public class AbilityEffectRefreshedEvent(IAbilityUser abilityUser, IAbility ability, IEffect effect, IAbilityTarget? target) : AbilityEffectEvent(abilityUser, ability, effect, target)
{
}
