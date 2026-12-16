namespace OSK.Petra.Abilities.Models;

/// <summary>
/// How often an effect's chance is rolled during an execution.
/// </summary>
public enum EffectChanceScope
{
    /// <summary>
    /// Each target gets its own roll, so the effect can apply to some targets and miss others.
    /// </summary>
    PerTarget,

    /// <summary>
    /// One roll per execution decides whether the effect applies to every target or none.
    /// </summary>
    PerExecution
}
