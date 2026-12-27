namespace OSK.Petra.Abilities.Models;

/// <summary>
/// Changes an ability's details for a single execution, for example lowering its cost or shortening its execution time.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Modifiers work on a copy of the details, so the user's base details are never changed.</item>
/// </list>
/// </remarks>
public interface IAbilityModifier
{
    /// <summary>
    /// The chance, from 0 to 1, that the modifier applies to an execution. Null always applies.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item><see cref="IAbilityHandler.ValidateProvisions"/> skips modifiers with a chance, since it doesn't roll.</item>
    /// </list>
    /// </remarks>
    double? Chance { get; }

    void Modify(IAbilityExecutionContext context);
}
