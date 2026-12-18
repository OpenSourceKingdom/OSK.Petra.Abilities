using OSK.Petra.Abilities.Models;

namespace OSK.Petra.Abilities.Events;

/// <summary>
/// The base for events about an effect applied by an ability.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Events while the effect is being applied are raised on the caster's <see cref="IAbilityManager.AbilityEvent"/>. Events about a tracked effect are raised on the owner's <see cref="IEffectManager.EffectEvent"/>.</item>
/// </list>
/// </remarks>
public abstract class AbilityEffectEvent(IAbilityUser abilityUser, IAbility ability, IEffect effect, IAbilityTarget? target) : AbilityEvent(abilityUser, ability)
{
    public IEffect Effect { get; } = effect;

    /// <summary>
    /// The target the effect applies to, or null for effects that don't require a target.
    /// </summary>
    public IAbilityTarget? Target { get; } = target;
}
