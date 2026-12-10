using OSK.Petra.Abilities.Events;
using System;
using System.Collections.Generic;
using System.Text;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityManager: IDisposable
{
    event Action<IAbilityEvent>? AbilityEvent;

    void Refresh();
}
