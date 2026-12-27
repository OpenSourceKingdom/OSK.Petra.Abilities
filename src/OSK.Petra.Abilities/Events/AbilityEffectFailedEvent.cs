using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the caster's ability manager when an effect doesn't land. The rest of the execution still applies.
/// </summary>
public class AbilityEffectFailedEvent(IAbilityUser user, IAbility ability, IEffect effect, IAbilityTarget? target, AbilityExecutionStatusCode status) : AbilityEffectEvent(user, ability, effect, target)
{
    /// <summary>
    /// Why the effect failed. Currently always <see cref="AbilityExecutionStatusCode.ChanceFailed"/>.
    /// </summary>
    public AbilityExecutionStatusCode StatusCode { get; } = status;
}
