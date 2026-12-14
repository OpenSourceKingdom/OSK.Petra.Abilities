using OSK.Petra.Abilities.Events;
using System;

namespace OSK.Petra.Abilities.Models;

public interface IEffectManager
{
    event Action<AbilityEffectEvent> EffectEvent;
}
