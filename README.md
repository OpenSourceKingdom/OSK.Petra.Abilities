# OSK.Petra.Abilities

Provides an engine-agnostic system for executing abilities and tracking the effects they apply. It handles the parts most games
rebuild for every project: costs, cooldowns, cast times, target selection, chance rolls, effects that last and tick over time,
stacking, and effects that block abilities (stuns, silences) or remove other effects (cleanses).

## Packages

| Package | What it contains |
|---|---|
| `OSK.Petra.Abilities` | The engine-agnostic ability system |
| `OSK.Petra.Godot.Abilities` | Resources to configure abilities and effects in Godot |

The library decides *when* things happen and reports them through events. Your game decides *what* happens: an effect's `Apply`
method is where damage is dealt or a stat is changed.

## Concepts

- `IAbilitySystem`: The entry point. It holds an ability manager for each user and an effect manager for each participant with
  effects, and you call `Update` on it once per frame or tick.
- `IAbilityParticipant`: A game object that takes part in abilities. `IAbilityUser` has and executes abilities, and
  `IAbilityTarget` can be targeted and have effects applied. One object can be both.
- `IAbility` / `IEffect`: The core definitions, shared by everyone. An ability is a container for effects. An effect does the
  actual work when it's applied.
- `AbilityDetails` / `EffectDetails`: The runtime values for one user, such as cost, cooldown, cast time, chance, lifetime and
  stacks. Users return these from `GetAbilityDetails`, so a level 3 fireball can return stronger details than a level 1 one.
- `IAbilityManager` / `IAbilityHandler`: A user's abilities. The handler executes an ability and exposes its cooldown, cast
  progress and blockers.
- `IEffectManager` / `IEffectHandler`: The active effects on one participant, with their stacks, runtime and progress.
- `IAbilityTargetProvider`: Picks an execution's targets when the execution completes, for example the clicked unit or
  everyone in an area.
- `IEffectLifetime` / `IEffectScheduler`: How long an effect lasts, and when it runs during that time.
- `IAbilityModifier` / `IEffectModifier`: Change the details for a single execution or effect application, for example a
  cheaper spell or a longer burn.

## Getting started

Register the system along with a probability roller, which is used for chance rolls:

```csharp
services.AddProbabilities();
services.AddAbilitySystem();
```

Or pass your own roller, for example a seeded one for replays, without registering it in the container:

```csharp
services.AddAbilitySystem(seededRoller);
```

Implement `IAbilityUser` on the objects that have abilities, and `IAbilityTarget` on the objects that can be targeted:

```csharp
public class Hero : IAbilityUser, IAbilityTarget
{
    public int OwnerId => Player.Id;

    public int TeamId => Player.TeamId; // the owner id when there are no teams

    public bool CanTarget => IsAlive;

    public IEnumerable<AbilityDetails> GetAbilityDetails()
        => KnownSpells.Select(spell => spell.CreateDetails(this));

    public ProvisionExpenditureSummary TryExpendProvisions(IAbility ability, IEnumerable<Provision> requiredProvisions, bool commitExpenditure)
        => Resources.TryExpend(requiredProvisions, commitExpenditure);

    public IEnumerable<IAbilityModifier> GetAbilityModifiers() => Equipment.AbilityModifiers;

    public IEnumerable<IEffectModifier> GetEffectModifiers() => Equipment.EffectModifiers;
}
```

Describe an ability through its details:

```csharp
new AbilityDetails
{
    Ability = fireball,
    RequiredProvisions = [new Provision(ManaId, 30)],
    ExecutionTime = TimeSpan.FromSeconds(1.5),
    Cooldown = new AbilityCooldown { Duration = TimeSpan.FromSeconds(8), CooldownStartPhase = CooldownStartPhase.OnExecutionComplete },
    TargetProvider = new ClickTargetProvider(hero),
    Effects =
    [
        new EffectDetails { Effect = fireDamage },
        new EffectDetails
        {
            Effect = burn,
            Chance = 0.5,
            MaxStacks = 3,
            Lifetime = new DurationLifetime(TimeSpan.FromSeconds(6)),
            Scheduler = new IntervalScheduler(TimeSpan.FromSeconds(1))
        }
    ]
};
```

Then add your users, execute abilities and update the system from your game loop:

```csharp
var abilities = abilitySystem.AddUser(hero);
abilities.AbilityEvent += abilityEvent => ui.Show(abilityEvent);

if (abilities.TryGetHandler(fireball.Id, out var handler))
{
    var result = handler.Execute();
}

// Every frame
abilitySystem.Update(deltaTime);

// When the hero leaves the game
abilitySystem.RemoveParticipant(hero);
```

To look up a manager without creating one, use `TryGetAbilityManager` or `TryGetEffectManager`. A participant has no effect
manager until a tracked effect lands on it or you call `AddTarget`.

## Executing an ability

`IAbilityHandler.Execute` runs these steps:

1. **Checks.** The execution is rejected, without spending anything or raising events, if the ability is passive, removed,
   blocked, already executing, on cooldown, waiting on its last effects, or too expensive.
2. **Start.** Ability modifiers are applied to a copy of the details, the provisions are spent and
   `AbilityExecutionStartedEvent` is raised.
3. **Execution time.** The handler waits for `ExecutionTime` to pass. `CurrentExecution` exposes the cast's progress for a cast
   bar.
4. **Targets.** If the target provider isn't ready, for example while the player picks a spot, the handler raises
   `AbilityAwaitingTargetsEvent` and waits. Once it's ready, the targets are picked once. If every effect needs a target
   and none of them accepts any, the execution fails with `InvalidTargetSelector`.
5. **Chance.** The ability's `Chance` is rolled. If it fails, nothing is applied.
6. **Effects.** Each effect runs its effect modifiers, rolls its own chance and lands. Its `Targeting` decides who gets it:
   each target it accepts (`Required`), the same but once without a target if there are none (`Optional`), or always the caster,
   even if the other effects hit nobody (`User`).

A delayed execution returns `DelayedExecution`, and its outcome arrives through events. Cancelling an execution keeps the spent
provisions, and `AbilityExecutionCancelledEvent.SpentProvisions` lists them so you can choose to refund them.

The cooldown starts at its `CooldownStartPhase`: when the execution starts, when it completes, or when the last effect it
applied wears off.

### Showing timers

Each phase of an ability has its own timer on the handler: `ExecutionTimer`, `ActiveTimer` (the effects an `OnEffectEnd`
cooldown is waiting on) and `CooldownTimer`. Each effect has a `Timer` too. A timer is null when there's nothing to count down
or no known end, such as while waiting for targets or on a permanent effect. `Progress` is the share
of the duration that has passed, from 0 to 1:

```csharp
if (handler.ActiveTimer is { } timer)
{
    ui.ShowCountdown(timer.TimeRemaining, timer.Progress);
}
else if (handler.WaitingOnEffects)
{
    ui.ShowActiveIndefinitely();
}
```

`ActiveEffects` lists every effect of the ability that's still running, including ones it isn't waiting on.

## Effects

An effect runs whenever its scheduler says so, for as long as its lifetime lasts. Each update checks the lifetime first, so an
effect never runs after its lifetime completes. The library includes:

- **`DurationLifetime`:** lasts for a set time.
- **`PermanentLifetime`:** lasts until it's terminated or its owner is removed from the system.
- **`ProximityLifetime`:** lasts until the owner is further than a set distance from the caster. It's abstract: inherit from
  it and implement `GetDistance`, so you can measure with your engine's own positions.
- **`IntervalScheduler`:** runs once every interval. By default it also runs when applied, so a 6 second duration with a 1 second
  interval runs 6 times.

You can write your own by implementing `IEffectLifetime` or `IEffectScheduler`. They're shared by every target, so they should
hold no state and read the effect's `Runtime` and `ExecutionCount` instead. If your lifetime ends at a known time, implement
`GetTimer` as well so it can be shown as a countdown.

```csharp
public class GodotProximityLifetime(float maxDistance) : ProximityLifetime(maxDistance)
{
    protected override float GetDistance(IAbilityUser initiator, IAbilityParticipant owner)
        => ((Node3D)initiator).GlobalPosition.DistanceTo(((Node3D)owner).GlobalPosition);
}
```

- **No lifetime** makes an effect instant: it's applied and ends straight away, without being tracked.
- **No scheduler** runs the effect once, when it's applied.
- **Lasting effects** are tracked on the target's effect manager. Lasting effects that go to the caster or have no target, such
  as a self-buff or a team bonus, are tracked on the caster's own effect manager.
- **Stacking** is counted per effect id on each owner, up to `MaxStacks`. `StackIncrementBehavior` decides whether a new stack
  restarts the lifetime, and `StackReductionBehavior` decides whether stacks wear off one at a time or all at once.
- **`CanApplyTo`** lets an effect choose from the ability's targets, so one area can damage enemies and heal allies. It accepts
  every target by default.
- **`Apply`** runs again whenever the lifetime restarts, such as when a stack refreshes it or wears off. A stat buff should set
  its bonus from `StackCount` rather than add to it each time.
- **`Remove`** is called once when the effect ends, so a stat buff can undo itself.

Effects and effect modifiers can act on the effect's owner through their context. In these examples, the other `IEffect`
members are left out:

```csharp
public class Stun : IEffect
{
    // Blocks every ability for as long as the stun is active
    public void Apply(IEffectContext context) => context.BlockAbilities(ability => true);
}

public class Cleanse : IEffect
{
    public void Apply(IEffectContext context)
        => context.TerminateEffects(effect => effect.Effect.Tags.Contains("Debuff"));
}
```

A blocked ability returns `Blocked` with the blocking effects, and `AbilityBlockedEvent` / `AbilityUnblockedEvent` are raised
as that changes. A cast in progress is interrupted when its ability becomes blocked, unless `AbilityDetails.IsInterruptible` is
turned off.

## Events

- **Ability manager (`IAbilityManager.AbilityEvent`):** everything about the user's abilities, such as executions, targets,
  cooldowns, blocks and refreshes, plus each effect as the execution applies it.
- **Effect manager (`IEffectManager.EffectEvent`):** what happens to a tracked effect after it lands, such as being applied,
  changing stacks, being refreshed, expiring or being terminated.

## Notes

- The system isn't thread-safe. Call it from the thread that runs your game loop.
- Call `IAbilityManager.Refresh` when a user gains or loses abilities or their details change, for example after equipping a
  wand that grants a spell. Running cooldowns and casts are kept.
- Each user should create its own target provider, since providers can hold state for an execution.

## Godot

The Godot package provides resources to configure abilities and effects, from within the Godot editor or via code directly.

The following can be configured using this package:
- `AbilityResource`: an ability's definition (id, name, tags, passive/auto apply) and its base stats: cooldown, execution time, cost, chance and the effects it applies
- `EffectResource`: a base resource for effects with their base stats: stacks, chance, lifetime and schedule. Its targeting and `Validators` decide which of the ability's targets get it, or whether it goes to the user. Inherit from it to define what an effect does when applied and removed
- `AbilityCooldownResource`: a cooldown duration and when it starts
- Lifetimes: `DurationLifetimeResource`, `PermanentLifetimeResource` and `ProximityLifetimeResource`
- Schedulers: `IntervalSchedulerResource`
- Targeting, in 2D and 3D: `Shape2DTargetingResource`/`Shape3DTargetingResource` (every target inside any Godot shape, such as a circle or sphere), `Ray2DTargetingResource`/`Ray3DTargetingResource` (targets along a line, optionally piercing), `DesignatedTargetingResource` (waits for one or more targets to be designated, such as by the player, an AI or a lock-on) and `SelfTargetingResource` (the ability user itself)
- `TargetValidatorResource`: a base resource for a condition that targets must meet, added to the `Validators` of an effect to choose who gets it, or of a targeting resource to limit who the ability can pick. `RelationshipTargetValidatorResource` allows targets by their owner and team; inherit from the base for other conditions

Targeting resources only hold settings and are shared by every user of an ability. Each user gets its own target provider from `TargetingResource.CreateProvider(user)`. 2D and 3D targeting needs the `IAbilityUser` to be a `Node2D` or `Node3D`, which the query is placed around.
A collider counts as a target when it, or its nearest parent node, implements `IAbilityTarget`; override `TargetingResource.ResolveTarget` to change that.

An ability user builds its ability details from these resources with `AbilityResource.ToAbilityDetails(user, targetProvider)`, which also asks each effect for its details with `EffectResource.ToEffectDetails(user)`.
Both return the base stats by default; override them to scale the stats by the user's level or state.

Register the ability system with `services.AddGodotAbilitySystem()`, which uses the `IProbabilityRoller` from the container, or pass a roller with `services.AddGodotAbilitySystem(probabilityRoller)`.

# Documentation
A [Docs Page](https://opensourcekingdom.github.io/OSK.Petra.Abilities/index.html) is available to help with code search

# Contributions and Issues
Any and all contributions are appreciated! Please be sure to follow the branch naming convention OSK-{issue number}-{deliminated}-{branch}-{name} as current workflows rely on it for automatic issue closure. Please submit issues for discussion and tracking using the github issue tracker.
