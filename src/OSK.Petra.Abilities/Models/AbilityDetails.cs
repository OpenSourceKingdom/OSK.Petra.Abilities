using OSK.Petra.Provisions.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// An ability as one user has it: the runtime values that can differ per user, such as cost, cooldown and effects.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Returned by <see cref="IAbilityUser.GetAbilityDetails"/>, so a user can return stronger details for a higher-level ability.</item>
/// <item>Each execution works on a copy that <see cref="IAbilityModifier"/>s can change, so the base details stay intact.</item>
/// </list>
/// </remarks>
public class AbilityDetails
{
    /// <summary>
    /// The ability these details are for. Required.
    /// </summary>
    public required IAbility Ability { get; init; }

    /// <summary>
    /// The ability's cooldown. Null means no cooldown.
    /// </summary>
    public AbilityCooldown? Cooldown { get; set; }

    /// <summary>
    /// How long an execution takes before its targets are picked and its effects applied, like a cast time. Null or zero completes straight away.
    /// </summary>
    public TimeSpan? ExecutionTime { get; set; }

    /// <summary>
    /// The provider that picks the ability's targets when an execution completes.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Required when the <see cref="IEffect.Targeting"/> of any of the ability's effects is <see cref="EffectTargeting.Required"/>. Adding or refreshing a user without one throws.</item>
    /// <item>The ability user should create a new provider for itself, since providers can hold state for the user's executions.</item>
    /// <item><see cref="AbilityExecutionOptions.TargetProvider"/> overrides this provider for a single execution.</item>
    /// </list>
    /// </remarks>
    public IAbilityTargetProvider? TargetProvider { get; init; }

    /// <summary>
    /// The cost of each execution, spent through <see cref="IAbilityUser.TryExpendProvisions"/> when the execution starts.
    /// </summary>
    public IEnumerable<Provision> RequiredProvisions { get; set; } = [];

    /// <summary>
    /// The chance, from 0 to 1, that a completed execution applies its effects. Null always applies.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>A failed roll returns <see cref="AbilityExecutionStatusCode.ChanceFailed"/>, keeps the spent provisions and applies no effects.</item>
    /// </list>
    /// </remarks>
    public double? Chance { get; set; }

    /// <summary>
    /// Whether an execution in progress is cancelled when an effect starts blocking the ability. Defaults to true.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The cancellation raises <see cref="Events.AbilityExecutionCancelledEvent"/> with the spent provisions.</item>
    /// <item>An uninterruptible execution still completes while blocked, but a new one can't start.</item>
    /// </list>
    /// </remarks>
    public bool IsInterruptible { get; set; } = true;

    /// <summary>
    /// The effects the ability applies, with their runtime values for this user.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The ability user builds these alongside the rest of the details, so an ability at a higher level can return stronger effects.</item>
    /// <item>Ability modifiers can change them, and the change only lasts for that execution.</item>
    /// </list>
    /// </remarks>
    public List<EffectDetails> Effects { get; set; } = [];

    internal bool RequiresTarget => Effects?.Any(effect => effect.Effect.Targeting is EffectTargeting.Required) ?? false;

    // Modifiers change the details for a single execution, so each execution works on a copy to keep the user's base details intact
    internal AbilityDetails Copy()
        => new()
        {
            Ability = Ability,
            Cooldown = Cooldown,
            ExecutionTime = ExecutionTime,
            TargetProvider = TargetProvider,
            RequiredProvisions = [.. RequiredProvisions],
            Chance = Chance,
            IsInterruptible = IsInterruptible,
            Effects = Effects?.Select(effect => effect.Copy()).ToList() ?? []
        };
}
