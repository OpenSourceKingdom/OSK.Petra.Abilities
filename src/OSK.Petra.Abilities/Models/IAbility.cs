using System;

namespace OSK.Petra.Abilities.Models;

/// <summary>
/// The core definition of an ability, shared by every user that has it.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Values that change per user or per execution, such as cooldowns, costs and effects, live on <see cref="AbilityDetails"/> instead.</item>
/// </list>
/// </remarks>
public interface IAbility
{
    /// <summary>
    /// Identifies the ability. A user can only have one ability with each id.
    /// </summary>
    Guid Id { get; }

    string Name { get; }

    string? Description { get; }

    /// <summary>
    /// Labels for grouping abilities, for example so a silence effect can block every ability tagged as a spell.
    /// </summary>
    string[] Tags { get; }

    /// <summary>
    /// Whether the ability executes itself on each update whenever it's able to, without being called.
    /// </summary>
    bool AllowAutoApply { get; }

    /// <summary>
    /// Whether the ability can't be executed manually. A passive ability only executes when <see cref="AllowAutoApply"/> is set.
    /// </summary>
    bool IsPassive { get; }
}
