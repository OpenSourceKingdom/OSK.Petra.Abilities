namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Optional settings for a single execution of an ability.
/// </summary>
public class AbilityExecutionOptions
{
    /// <summary>
    /// A target provider to use for this execution instead of <see cref="AbilityDetails.TargetProvider"/>.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>When set, it overrides the ability's own provider for this execution only, for example to let AI pick targets.</item>
    /// </list>
    /// </remarks>
    public IAbilityTargetProvider? TargetProvider { get; init; }
}
