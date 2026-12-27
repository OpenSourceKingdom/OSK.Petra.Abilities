using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the ability manager when an execution starts, after its provisions are spent.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>The handler is already executing, so its <see cref="IAbilityHandler.ExecutionTimer"/> can be read and the execution can be cancelled.</item>
/// </list>
/// </remarks>
public class AbilityExecutionStartedEvent(IAbilityUser abilityUser, IAbility ability) : AbilityEvent(abilityUser, ability)
{
}
