using System;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityExecutionContext
{
    IServiceProvider Services { get; }

    AbilityDetails AbilityDetails { get; }
}
