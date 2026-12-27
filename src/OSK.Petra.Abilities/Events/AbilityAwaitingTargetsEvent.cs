using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// Raised on the ability manager once per execution when its execution time has passed but its target provider isn't ready.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Use it to let the player pick targets. The execution completes on the first update after <see cref="IAbilityTargetProvider.IsReady"/> becomes true.</item>
/// </list>
/// </remarks>
public class AbilityAwaitingTargetsEvent(IAbilityUser abilityUser, IAbility ability, IAbilityTargetProvider targetProvider) : AbilityEvent(abilityUser, ability)
{
    /// <summary>
    /// The provider the execution is waiting on.
    /// </summary>
    public IAbilityTargetProvider TargetProvider { get; } = targetProvider;
}
