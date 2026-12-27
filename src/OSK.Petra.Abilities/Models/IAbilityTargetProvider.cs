using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Picks the targets for an ability when its execution completes, for example a clicked unit, an area or a line.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item><see cref="GetTargets"/> is called once per execution, after the execution time has passed and <see cref="IsReady"/> is <see langword="true"/>.</item>
/// <item>Untargetable and <see langword="null"/> targets returned by <see cref="GetTargets"/> are skipped.</item>
/// <item>A provider can hold state for one execution, such as waiting for the player to click, so it shouldn't be shared between ability users.</item>
/// </list>
/// </remarks>
public interface IAbilityTargetProvider
{
    /// <summary>
    /// Whether the provider can pick its targets now.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>While this is <see langword="false"/>, the execution waits and raises <see cref="Events.AbilityAwaitingTargetsEvent"/> once, so the game can let the player choose targets.</item>
    /// <item>The handler checks it again on every update. Most providers are always ready.</item>
    /// </list>
    /// </remarks>
    bool IsReady { get; }

    /// <summary>
    /// The targets for the completing execution. Each effect is applied to the ones it accepts, unless it only applies to the user.
    /// </summary>
    IEnumerable<IAbilityTarget> GetTargets();
}
