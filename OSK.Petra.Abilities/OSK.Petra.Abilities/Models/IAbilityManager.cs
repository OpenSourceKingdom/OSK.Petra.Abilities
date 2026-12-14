using OSK.Petra.Abilities.Events;
using System;

namespace OSK.Petra.Abilities.Models;

public interface IAbilityManager: IDisposable
{
    event Action<AbilityUserEvent>? AbilityEvent;

    void Refresh();
}
