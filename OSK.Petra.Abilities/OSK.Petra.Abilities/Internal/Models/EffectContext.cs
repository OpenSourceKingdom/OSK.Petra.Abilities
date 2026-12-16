using OSK.Petra.Abilities.Models;
using System;

namespace OSK.Petra.Abilities.Internal.Models;

internal class EffectContext(IServiceProvider services, IAbilityUser initiator, IEffect effect, IAbilityTarget? target) : IEffectContext
{
    #region IEffectContext

    public IServiceProvider Services => services;

    public IAbilityUser Initiator => initiator;

    public IEffect AppliedEffect => effect;

    public IEffectLifetime Lifetime => effect.Lifetime;

    public IAbilityTarget? Target => target;

    // Effects are applied once and not tracked yet, so every application is a single stack with no runtime
    public ulong StackCount => 1;

    public TimeSpan Runtime => TimeSpan.Zero;

    #endregion
}
