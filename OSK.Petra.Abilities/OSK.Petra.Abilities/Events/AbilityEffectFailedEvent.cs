using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

public class AbilityEffectFailedEvent(IAbilityUser user, IAbility ability, IEffect effect, IAbilityTarget? target, AbilityExecutionStatusCode status) : AbilityEffectEvent(user, ability, effect, target)
{
    public AbilityExecutionStatusCode StatusCode { get; } = status;
}
