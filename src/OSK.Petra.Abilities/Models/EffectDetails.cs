namespace OSK.Petra.Abilities.Models;

/// <summary>
/// An effect as an ability applies it: the runtime values that can differ per user and per application.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Listed on <see cref="AbilityDetails.Effects"/>. Ability modifiers can change them per execution, and <see cref="IEffectModifier"/>s per application.</item>
/// </list>
/// </remarks>
public class EffectDetails
{
    /// <summary>
    /// The effect these details are for. Required.
    /// </summary>
    public required IEffect Effect { get; init; }

    /// <summary>
    /// The most stacks the effect can have on one owner. Null, or anything below 1, means the effect doesn't stack.
    /// </summary>
    public long? MaxStacks { get; set; }

    /// <summary>
    /// The chance, from 0 to 1, that the effect applies. Null always applies.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The effect is only rolled after the ability's own <see cref="AbilityDetails.Chance"/> succeeds.</item>
    /// <item>A failed roll skips the effect without failing the execution.</item>
    /// <item><see cref="ChanceScope"/> sets whether it's rolled per target or once per execution. Effects applied to the user or without a target are applied once, so they roll once either way.</item>
    /// </list>
    /// </remarks>
    public double? Chance { get; set; }

    /// <summary>
    /// Whether <see cref="Chance"/> is rolled for each target or once per execution. Defaults to <see cref="EffectChanceScope.PerTarget"/>.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>A per-execution roll happens before <see cref="IEffectModifier"/>s run, so they can't change it.</item>
    /// </list>
    /// </remarks>
    public EffectChanceScope ChanceScope { get; set; }

    /// <summary>
    /// How long the effect lasts once applied. Null makes the effect instant, so it's applied and ends without being tracked.
    /// </summary>
    public IEffectLifetime? Lifetime { get; set; }

    /// <summary>
    /// When the effect runs during its lifetime. Null runs it once, when it's applied.
    /// </summary>
    public IEffectScheduler? Scheduler { get; set; }

    internal EffectDetails Copy()
        => new()
        {
            Effect = Effect,
            MaxStacks = MaxStacks,
            Chance = Chance,
            ChanceScope = ChanceScope,
            Lifetime = Lifetime,
            Scheduler = Scheduler
        };
}
