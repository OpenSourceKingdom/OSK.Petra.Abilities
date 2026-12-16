using OSK.Petra.Provisions.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OSK.Petra.Abilities.Models;

public class AbilityDetails
{
    public IAbility Ability { get; init; }

    public AbilityCooldown? Cooldown { get; set; }

    public TimeSpan? ExecutionTime { get; set; }

    /// <summary>
    /// The provider that picks the ability's targets when an execution completes.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Required when any of the ability's effects has <see cref="IEffect.RequiresTarget"/> set. Adding or refreshing a user without one throws.</item>
    /// <item>The ability user should create a new provider for itself, since providers can hold state for the user's executions.</item>
    /// <item><see cref="AbilityExecutionOptions.TargetProvider"/> overrides this provider for a single execution.</item>
    /// </list>
    /// </remarks>
    public IAbilityTargetProvider? TargetProvider { get; init; }

    public IEnumerable<Provision> RequiredProvisions { get; set; } = [];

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

    internal bool RequiresTarget => Effects?.Any(effect => effect.Effect.RequiresTarget) ?? false;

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
