using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityExecutionContext
{
    IServiceProvider Services { get; }

    AbilityDetails AbilityDetails { get; }
}
