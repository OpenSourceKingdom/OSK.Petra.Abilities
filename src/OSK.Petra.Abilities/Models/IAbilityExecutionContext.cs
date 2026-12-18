using System;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// An execution about to start, as seen by an <see cref="IAbilityModifier"/>.
/// </summary>
public interface IAbilityExecutionContext
{
    IServiceProvider Services { get; }

    /// <summary>
    /// A copy of the ability's details for this execution only. Changes here don't affect the user's base details.
    /// </summary>
    AbilityDetails AbilityDetails { get; }
}
