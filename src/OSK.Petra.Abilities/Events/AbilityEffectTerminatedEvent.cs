using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the owner's effect manager when a tracked effect is ended early, by <see cref="IEffectHandler.Terminate"/>, <see cref="IEffectManager.Terminate"/> or another effect.
/// </summary>
public class AbilityEffectTerminatedEvent(IAbilityUser abilityUser, IAbility ability, IEffect effect, IAbilityTarget? target) : AbilityEffectEvent(abilityUser, ability, effect, target)
{
}
