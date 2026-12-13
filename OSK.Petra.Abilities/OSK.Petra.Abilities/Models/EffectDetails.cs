namespace OSK.Petra.Abilities.Models;

public class EffectDetails
{
    public IEffect Effect { get; }

    public long? MaxStacks { get; }

    public double? Chance { get; }

    public IEffectLifetime? Lifetime { get; }
}
