using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public interface IEffectContext
{
    IServiceProvider Services { get; }

    IAbilityUser Initiator { get; }

    IEffect AppliedEffect { get; }

    IEffectLifetime Lifetime { get; }

    IAbilityTarget Target { get; }

    ulong StackCount { get; }

    TimeSpan Runtime { get; }
}
