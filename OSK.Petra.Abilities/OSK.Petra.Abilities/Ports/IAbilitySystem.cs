using OSK.Petra.Abilities.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Ports;

public interface IAbilitySystem
{
    void Update(TimeSpan deltaTime);

    IAbilityManager AddUser(IAbilityUser user);
}
