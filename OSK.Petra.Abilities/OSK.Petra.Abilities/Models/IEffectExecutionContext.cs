using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public interface IEffectExecutionContext
{
    IServiceProvider Services { get; }

    EffectDetails EffectDetails { get; }
}
