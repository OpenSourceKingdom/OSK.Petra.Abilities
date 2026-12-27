namespace OSK.Petra.Abilities.Models;

/// <summary>
/// A participant that abilities can target and that effects can be applied to.
/// </summary>
public interface IAbilityTarget : IAbilityParticipant
{
    /// <summary>
    /// Whether the target can currently be targeted. Targets that can't are skipped when an execution picks its targets.
    /// </summary>
    bool CanTarget { get; }
}
