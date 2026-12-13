using System;

namespace OSK.Petra.Abilities.Models;

public interface IEffectExecutionContext
{
    IServiceProvider Services { get; }

    EffectDetails EffectDetails { get; }
}
