namespace OSK.Petra.Abilities.Models;

public interface IAbilityTarget : IAbilityParticipant
{
    bool CanTarget { get; }
}
