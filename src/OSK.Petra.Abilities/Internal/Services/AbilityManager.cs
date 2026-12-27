using OSK.Petra.Abilities.Events;
using OSK.Petra.Abilities.Models;
using OSK.Petra.Probabilities.Ports;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace OSK.Petra.Abilities.Internal.Services;

internal class AbilityManager : IAbilityManager
{
    #region Variables

    private readonly AbilitySystem _system;
    private readonly IProbabilityRoller _probabilityRoller;
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<Guid, AbilityHandler> _handlers = [];
    private bool _disposed;

    #endregion

    #region Constructors

    public AbilityManager(IAbilityUser user, AbilitySystem system, IProbabilityRoller probabilityRoller, IServiceProvider serviceProvider)
    {
        User = user;
        _system = system;
        _probabilityRoller = probabilityRoller;
        _serviceProvider = serviceProvider;

        Refresh();
    }

    #endregion

    #region IAbilityManager

    public event Action<AbilityUserEvent>? AbilityEvent;

    public IAbilityUser User { get; }

    public IReadOnlyCollection<IAbilityHandler> Handlers => _handlers.Values;

    public bool TryGetHandler(Guid abilityId, [NotNullWhen(true)] out IAbilityHandler? handler)
    {
        if (_handlers.TryGetValue(abilityId, out var abilityHandler))
        {
            handler = abilityHandler;
            return true;
        }

        handler = null;
        return false;
    }

    public void Refresh()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(AbilityManager));
        }

        var currentAbilityIds = new HashSet<Guid>();
        var addedAbilities = new List<IAbility>();
        foreach (var details in User.GetAbilityDetails() ?? [])
        {
            if (details?.Ability is null)
            {
                throw new InvalidOperationException($"The ability user returned ability details without an {nameof(AbilityDetails.Ability)}.");
            }
            if (details.Effects?.Any(effect => effect?.Effect is null) ?? false)
            {
                throw new InvalidOperationException($"The ability {details.Ability.Id} has effect details without an {nameof(EffectDetails.Effect)}.");
            }
            if (details.RequiresTarget && details.TargetProvider is null)
            {
                throw new InvalidOperationException($"The ability {details.Ability.Id} has effects that require a target but no {nameof(AbilityDetails.TargetProvider)}.");
            }

            currentAbilityIds.Add(details.Ability.Id);

            // Existing handlers are kept so running cooldowns and executions survive the refresh
            if (_handlers.TryGetValue(details.Ability.Id, out var handler))
            {
                handler.UpdateDetails(details);
            }
            else
            {
                _handlers[details.Ability.Id] = CreateHandler(details);
                addedAbilities.Add(details.Ability);
            }
        }

        var removedHandlers = _handlers.Values.Where(handler => !currentAbilityIds.Contains(handler.Ability.Id)).ToList();
        foreach (var handler in removedHandlers)
        {
            _handlers.Remove(handler.Ability.Id);
            handler.Remove(raiseEvents: true);
        }

        Raise(new AbilitiesRefreshedEvent(User, addedAbilities, [.. removedHandlers.Select(handler => handler.Ability)]));
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var handler in _handlers.Values)
        {
            handler.Remove(raiseEvents: false);
        }

        _handlers.Clear();
        _system.RemoveManager(this);
    }

    #endregion

    #region Helpers

    internal void Update(TimeSpan deltaTime)
    {
        // Event subscribers can refresh or dispose this manager mid-update, so the handlers are copied first
        foreach (var handler in _handlers.Values.ToList())
        {
            handler.Update(deltaTime);
        }
    }

    internal AbilitySystem System => _system;

    internal void Raise(AbilityUserEvent abilityEvent)
    {
        AbilityEvent?.Invoke(abilityEvent);
    }

    internal void RefreshBlockers()
    {
        // Blocked handlers can cancel their executions, which raises events that subscribers can react to by refreshing
        foreach (var handler in _handlers.Values.ToList())
        {
            handler.UpdateBlockers(raiseEvents: true);
        }
    }

    private AbilityHandler CreateHandler(AbilityDetails abilityDetails)
    {
        var handler = new AbilityHandler(this, abilityDetails, _probabilityRoller, _serviceProvider);
        handler.UpdateBlockers(raiseEvents: false);

        return handler;
    }

    #endregion
}
