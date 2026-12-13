using System;
using System.Collections.Generic;

namespace OSK.Petra.Abilities.Models;

public interface IAbility
{
    Guid Id { get; }

    string Name { get; }

    string? Description { get; }

    string[] Tags { get; }

    bool AllowAutoApply { get; }

    bool IsPassive { get; }

    IEnumerable<IEffect> Effects { get; }
}
