# Summary

The `DCLib.Core.Rules` project is the rules engine that performs calculations and manages game state based on player inputs. It enforces and tracks the rules of the Digimon Card Game.

Due to the complexity of the game, the engine is composed of many services organised into tiers by what they are allowed to do and what they are allowed to depend on. This lets individual parts of the engine work independently while cooperating to resolve game actions and abilities.

The engine has three entry points, all at the top tier and none referencing another:

- **`PuzzleHandler`**: the server's API.
- **Public API (planned)**: the Lua scripts' API.
- **`InterruptiveHandler`**: the handler that resolves interrupts, called by atomic actions.

# Structure

:::mermaid
flowchart TB
TOP["Top-Level Handlers and API"]

    subgraph ACTIONS["Action Services"]
        A2["A2 · Player Actions"]
        A1["A1 · Gameplay Services"]
        A0["A0 · Atomic Actions"]
        A2 --> A1
        A1 --> A0
    end

    subgraph FOUNDATION["Foundation Services"]
        F4["F4 · Ability Activation"]
        F3["F3 · Derived Query"]
        F2["F2 · Effect State"]
        F1["F1 · Ability and Field Base"]
        F0["F0 · Repositories"]
        F4 --> F3
        F3 --> F2
        F2 --> F1
        F1 --> F0
    end

    TOP --> A2
    TOP --> F4

    A0 --> PORT(["IInterruptWindow"])
    PORT -.-> IH["InterruptiveHandler"]

    LUA["Public API · Planned"] --> A1
    LUA --> A0
    LUA --> F1
    LUA --> MSG["IGameMessageService"]

    classDef top fill:#dbeafe,stroke:#2563eb,color:#172554
    classDef api fill:#fef3c7,stroke:#d97706,color:#78350f
    classDef port fill:#f3e8ff,stroke:#9333ea,color:#581c87

    class TOP,IH top
    class LUA api
    class PORT port
:::

Solid arrows are constructor dependencies. Dotted arrows are the non-constructor links: "implements" and the delegate seam (see Ability Resolution).

# Architectural Principles

## Repositories

Repositories own the stored game state and are its single source of truth. They are the lowest layer of the Foundation services and depend on nothing above them.

Examples include repositories for abilities, ability stacks, effect flags, cards, characters, fields, and game state.

## Service Tiers

Services are split into two groups by one question: **can this service open an interrupt window?**

- **Foundation services** never open a window. `InterruptiveHandler` may consume them.
- **Action services** may open a window, now or in future. `InterruptiveHandler` must never reference them.

Dependencies point down. Foundation never depends on an Action service, a handler, or the Public API. Within a group, higher tiers may use lower tiers, and services in the same tier may depend on each other only if no cycle forms. Tiers describe what a service *can* do, not only what it does today. For example, `AtomicActionService` does not currently open a window but stays in Action, because memory movement may become interruptible.

### Foundation Services

- **F0 · Repositories:** Store and retrieve the game's underlying state.
- **F1 · Ability and Field Base:** Read-only queries for abilities, their handlers, and the locations of cards and characters.
- **F2 · Effect State:** Turn registered abilities into applied effects, manage triggered ability stacks, manual abilities, and resets. These services may *trigger* abilities but never act on cards.
- **F3 · Derived Query:** Calculate effective card and character values (`QueryCardService`, `QueryCharacterService`) by reading applied effects. These sit above F2 because the effective values depend on the effects applied to them.
- **F4 · Ability Activation:** Validate and run abilities, and ask players to choose when a choice is required.

Abilities are the base of Foundation because rules text lives in abilities: registered abilities become applied effects (F2), which determine effective values (F3), which are checked at activation (F4).

### Action Services

- **A0 · Atomic Actions:** Fundamental state changes, such as moving cards between zones. These are the services that call `IInterruptWindow`.
- **A1 · Gameplay Services:** Higher-level rules: playing cards, attacking, resolving procedures, and managing turns.
- **A2 · Player Actions:** The facade through which players initiate the actions they may choose.

## Triggering and Activation

Services only **trigger** abilities. When a player action or a game action should cause an ability to fire, the service adds it to the triggered ability stack. **Activation is the job of `PuzzleHandler`** (or `InterruptiveHandler` while a window is open), which takes triggered abilities from the stack and activates them.

## Ability Resolution

Activating an ability validates that it can be activated and then runs its `Operation` delegate. Operations query game state and call the Public API to act. Those calls reach the Action services, and when an action opens an interrupt window, the original action waits until the interrupt has been resolved.

This is the **delegate seam**: the delegates stored in the `AbilityRepository` (`Operation`, `Condition`, `Target`, `Value`) are the intentional upward path from Foundation to the Public API, and from there to Action services. It is a runtime link, not a constructor dependency, so it forms no dependency cycle.

## Interrupt Handling

The top tier has three siblings: `PuzzleHandler`, `InterruptiveHandler`, and the Public API. None references another.

- **`PuzzleHandler`:** The server API and outer loop. It drives phases, turns, attacks, and the rules check, and activates triggered abilities. It is locked while an interrupt window is open.
- **`InterruptiveHandler`:** The inner loop. Atomic actions call it through `IInterruptWindow`, and while it resolves the interrupt, the calling action is paused. It consumes Foundation services and `IGameMessageService` only, so it can never create a constructor cycle with the Action services that call it.

`IInterruptWindow` is the port between them. It is defined in the Foundation namespace, so Action services can depend on it without referencing the handler.

The pause is an `await`. The action that opened the window (for example, a deletion) does not finish until the window closes, and an `Operation` that triggered the action does not proceed until the interrupt resolves. Everything runs sequentially. Because of this, services that can open a window return `Task`, and `Operation` delegates return `Task<int>`.

The handler is responsible for keeping itself in a valid state:

- A nesting depth limit.
- Tracking each ability against the event instance that triggered it, so it cannot fire twice for one event or re-trigger from its own result.
- Closing the window in a `finally` block.
- No rules check while paused. Abilities triggered inside a window join the next cluster.
- A window opens before the first repository write of the action it interrupts.

## Event Hooks

Event hooks exist for two purposes only: **Overflow** (memory) and **setting flags** on cards and abilities so other abilities' conditions can be met. Hooks must not change state in a way that opens an interrupt window, and the engine guards against this. They run before triggered-ability conditions are evaluated.

Nothing can interrupt memory movement today. If that changes, the memory change should call the interrupt handler like any other atomic action, from a single choke point in `AtomicActionService` that also handles Overflow.

## Public API

The planned Public API is the ID-based interface that Lua scripts use. Lua scripts only supply the delegates attached to abilities. The engine opens interrupt windows, not the scripts.

The Public API uses Foundation services for lookups and queries, A0 and A1 services to perform actions, and `IGameMessageService` when player input is required. It does not call `PlayerActionService`, which is reserved for actions the player chooses directly. Scripted and ability-driven actions use the gameplay services instead.

## Top-Level Handlers
We should have 3 Handlers, 2 top-level handlers, and 1 base handler that establishes the rules.

The puzzle handler is meant to be used for Duel Puzzles, where we can create and set up the initial field state with characters from the beginning. It is also used for Unit Testing, as it is much easier to test scenarios with a specific board and field.

The game handler is meant to be used for the main game, and requires the normal set up of usual games, including mulligan, etc.

## Design Goals

The architecture aims to:

- Maintain a single source of truth for game state.
- Separate queries, effect management, ability activation, and gameplay execution.
- Keep service dependencies explicit and free of cycles.
- Let atomic actions pause for interrupts without depending on the handler.
- Provide a consistent interface for abilities and future Lua scripting.
- Keep player-chosen actions distinct from actions performed by card effects.