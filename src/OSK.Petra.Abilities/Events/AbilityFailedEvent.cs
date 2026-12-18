using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the ability manager when an execution that started fails to apply, because it found no targets or its chance roll failed.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Checks that reject an execution before it starts, such as cooldowns or costs, return a status and raise no event.</item>
/// </list>
/// </remarks>
public class AbilityFailedEvent(IAbilityUser abilityUser, IAbility ability, AbilityExecutionStatusCode status) : AbilityEvent(abilityUser, ability)
{
    /// <summary>
    /// Why the execution failed: <see cref="AbilityExecutionStatusCode.InvalidTargetSelector"/> or <see cref="AbilityExecutionStatusCode.ChanceFailed"/>.
    /// </summary>
    public AbilityExecutionStatusCode StatusCode { get; } = status;
}
