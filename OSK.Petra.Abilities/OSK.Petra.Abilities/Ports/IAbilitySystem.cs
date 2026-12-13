using OSK.Petra.Abilities.Models;
using System;

namespace OSK.Petra.Abilities.Ports;

public interface IAbilitySystem
{
    void Update(TimeSpan deltaTime);

    IAbilityManager AddUser(IAbilityUser user);
}
