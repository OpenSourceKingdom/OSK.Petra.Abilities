using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// The base for events about an ability user.
/// </summary>
public abstract class AbilityUserEvent(IAbilityUser abilityUser): IAbilitySystemEvent
{
    /// <summary>
    /// The user whose ability caused the event. For effect events, this is the user that cast the effect.
    /// </summary>
    public IAbilityUser AbilityUser { get; } = abilityUser;
}
