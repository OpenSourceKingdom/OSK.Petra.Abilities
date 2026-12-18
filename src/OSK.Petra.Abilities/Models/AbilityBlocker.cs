namespace OSK.Petra.Abilities.Models;

/// <summary>
/// An active effect that's blocking an ability.
/// </summary>
public class AbilityBlocker
{
    internal AbilityBlocker(IEffectHandler effect)
    {
        Effect = effect;
    }

    public IEffectHandler Effect { get; }
}
