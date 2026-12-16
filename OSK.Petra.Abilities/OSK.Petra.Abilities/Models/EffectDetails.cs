namespace OSK.Petra.Abilities.Models;

public class EffectDetails
{
    public IEffect Effect { get; init; }

    public long? MaxStacks { get; set; }

    /// <summary>
    /// The chance, from 0 to 1, that the effect applies. Null always applies.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The effect is only rolled after the ability's own <see cref="AbilityDetails.Chance"/> succeeds.</item>
    /// <item>A failed roll skips the effect without failing the execution.</item>
    /// <item><see cref="ChanceScope"/> sets whether it's rolled per target or once per execution. Effects that don't require a target are applied once, so they roll once either way.</item>
    /// </list>
    /// </remarks>
    public double? Chance { get; set; }

    public EffectChanceScope ChanceScope { get; set; }

    public IEffectLifetime? Lifetime { get; set; }

    internal EffectDetails Copy()
        => new()
        {
            Effect = Effect,
            MaxStacks = MaxStacks,
            Chance = Chance,
            ChanceScope = ChanceScope,
            Lifetime = Lifetime
        };
}
