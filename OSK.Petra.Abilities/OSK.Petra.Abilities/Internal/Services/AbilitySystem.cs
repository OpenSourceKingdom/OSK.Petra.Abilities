using OSK.Petra.Abilities.Models;
using OSK.Petra.Abilities.Ports;
using OSK.Petra.Probabilities.Ports;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OSK.Petra.Abilities.Internal.Services;

internal class AbilitySystem(IProbabilityRoller probabilityRoller, IServiceProvider serviceProvider) : IAbilitySystem
{
    #region Variables

    private readonly Dictionary<IAbilityUser, AbilityManager> _managers = [];

    #endregion

    #region IAbilitySystem

    public IAbilityManager AddUser(IAbilityUser user)
    {
        if (user is null)
        {
            throw new ArgumentNullException(nameof(user));
        }
        if (_managers.TryGetValue(user, out var manager))
        {
            return manager;
        }

        manager = new AbilityManager(user, this, probabilityRoller, serviceProvider);
        _managers[user] = manager;

        return manager;
    }

    public void RemoveParticipant(IAbilityParticipant participant)
    {
        if (participant is null)
        {
            throw new ArgumentNullException(nameof(participant));
        }

        if (participant is IAbilityUser user && _managers.TryGetValue(user, out var manager))
        {
            manager.Dispose();
        }
    }

    public void Update(TimeSpan deltaTime)
    {
        if (deltaTime < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime));
        }

        // Event subscribers can dispose managers mid-update, so the managers are copied first
        foreach (var manager in _managers.Values.ToList())
        {
            manager.Update(deltaTime);
        }
    }

    #endregion

    #region Helpers

    internal void RemoveManager(AbilityManager manager)
    {
        _managers.Remove(manager.User);
    }

    #endregion
}
