using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the owner's effect manager when a tracked effect gains a stack, or loses one as its lifetime completes.
/// </summary>
public class AbilityEffectStackChangedEvent(IAbilityUser abilityUser, IAbility ability, IEffect effect, IAbilityTarget? target, ulong previousStackCount, ulong newStackCount) : AbilityEffectEvent(abilityUser, ability, effect, target)
{
    public ulong PreviousStackCount { get; } = previousStackCount;

    public ulong NewStackCount { get; } = newStackCount;
}
