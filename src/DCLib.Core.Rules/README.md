# DCLib.Core.Rules

`DCLib.Core.Rules` is the Digimon Card Game rules engine class library. It is responsible for maintaining the live game state, evaluating core rules, calculating effective card and character values, managing abilities/effects, and resolving game actions.

## High-Level Architecture

The engine is organized into distinct, predictable tiers to maintain a clear separation of concerns, enforce unidirectional dependencies, and keep services easily testable in isolation:

:::mermaid
flowchart TB
    subgraph ENTRY["Entry Points & Adapters"]
        direction LR
        PH["IPuzzleHandler"]
        API["Public API"]
        GH["IFullGameHandler"]
    end

    subgraph ACTIONS["Action Services (A0 - A2)"]
        direction TB
        A2["A2 · Player Actions"]
        A1["A1 · Gameplay Rules"]
        A0["A0 · Atomic Actions"]
        A2 ~~~ A1
        A1 ~~~ A0
    end

    IH["Interrupt Handler"]

subgraph FOUNDATION["Foundation Services (F0 - F4)"]
direction TB
F4["F4 · Derived Ability Services"]
        F3["F3 · Derived Queries"]
        F2["F2 · Ability & Effect State"]
        F1["F1 · Base Queries"]
        F0["F0 · Repositories"]
        F4 ~~~ F3
        F3 ~~~ F2
        F2 ~~~ F1
        F1 ~~~ F0
    end

    PH ~~~ API
    API ~~~ GH
    ENTRY ~~~ ACTIONS
    ACTIONS ~~~ IH
    IH ~~~ FOUNDATION

    classDef entry fill:#dbeafe,stroke:#2563eb,color:#172554
    classDef interrupt fill:#f3e8ff,stroke:#9333ea,color:#581c87
    class PH,API,GH entry
    class IH interrupt
:::

## Core Service Layers

### 1. Foundation Services (F0 – F4)

* **F0 (Repositories):** Authoritative storage and source of truth for game state.
* **F1 (Base Queries):** Read-only lookups over raw stored state without higher-level calculations.
* **F2 (Ability & Effect State):** Manages applied effects, triggered queues, manual/quick abilities, and procedures. F2 registers the abilities that continuous abilities grant or copy directly through the repository, without a registration snapshot (see [Ability Registration](#ability-registration-and-character-details)).
* **F3 (Derived Queries):** Computes effective card and character properties by combining base data with active effects. This includes the derived ability queries (for example `Is{CardType}` on an ability's source, and the character details of a registered ability), which live in `DerivedQueryServices/Abilities`, not in the F1 `QueryAbilityService`.
* **F4 (Derived Ability Services):** Ability services that depend on derived character and card queries (F3). They register, activate and restrict abilities using effective values, such as a character's current type, level or DP, that only exist once applied effects have been computed. Members: ability registration, ability activation (validates activation conditions, checks restrictions, executes ability operations) and quick activation. "Derived" here means "may read derived values". It does not mean read-only, and the no-mutation rule below applies to query services, not to this tier.

### 2. Action Services (A0 – A2)

* **A0 (Atomic Actions):** Fundamental, low-level state changes (e.g., moving cards, updating memory).
* **A1 (Gameplay Rules):** Coordinates atomic actions to execute complex rules and sequences (e.g., attacks, playing cards, turn phases).
* **A2 (Player Actions):** Facade representing explicit, player-selected choices.

### 3. Entry Points & Interrupt Handling

* **Entry Points (`IBaseGameHandler`, `IPuzzleHandler`, `IFullGameHandler`, Public API):** Adapters exposed to external callers, scripts, and tests to orchestrate game setup and execution flows. Consumers depend on the interfaces (defined in `DCLib.Core.Rules.GameHandlers`); the handler classes are internal and are built by dependency injection with their services passed to the constructor. Handlers consume the shared loop through `IBaseGameHandler` rather than inheriting from it.
  * `IBaseGameHandler` is the shared game loop contract (`HandleAsync`). The internal `GameLoopHandler` implements it: triggered abilities, attacks, turn/phase transitions, player action choices and the rules check. It offers no way to create cards or characters.
  * `IPuzzleHandler` extends `IBaseGameHandler` with puzzle/test setup (`InitializeDuelPuzzle`, `AddCardToLocation`, `AddCardToCharacter`, `CreateCharacterOnField`). `PuzzleHandler` implements it, delegates `HandleAsync` to `IBaseGameHandler`, and is registered by `RegisterPuzzleHandler()`. Tests resolve `IPuzzleHandler`.
  * `IFullGameHandler` (planned) will extend `IBaseGameHandler`, consume it in the same way, and handle game startup (decks, hands, security) without exposing `CreateCharacterOnField` or `AddCardTo*`.
* **Interrupt Handler:** Manages the inner resolution loop when actions pause for interrupts, keeping control flow cleanly isolated from core atomic logic.

## Ability Registration and Character Details

Abilities reach the repository by two routes, which deliberately differ:

* **Authored abilities (Lua / Public API):** `AbilityService.RegisterAbility` is a thin adapter over the F4 `AbilityRegistrationService`. That service builds a `CharacterDetails` record through `QueryCharacterService` (effective type, level, DP and so on at the moment of registration), registers the ability through `IAbilityRepository`, and stores the details in a side map keyed by `AbilityId`. The ability's source details are therefore frozen as they were at registration.
* **Granted or copied abilities (F2):** `AppliedEffectService` registers abilities that a continuous ability grants or copies (`GrantAbilities`, `DuplicateAsStackAbility`) straight through the repository. They store no snapshot and always resolve their character from the newest game state. This is intentional: F2 cannot depend on F3, and these abilities exist only while the granting ability is active.

Reading the source of an ability goes through one lookup, `QueryAbilitySourceService` (F3): it returns the stored snapshot if one exists and otherwise queries the character live. Callers do not need to know which route registered the ability.

Rules that keep this safe:

* Registration details are stored in a side map, not on the ability. Cloning an ability gives the clone a new id, so a granted copy can never inherit a stale snapshot.
* `AbilityRegistrationService` is the only way authored abilities are registered, and nothing in F2 references it. Do not call `IAbilityRepository.RegisterAbility` directly for authored abilities.
* The F1 `QueryAbilityService` stays free of character and card logic. Any ability query that needs an effective character or card value belongs in F3.

## Dependency Principles

* **Directionality:** Action Services may depend on Foundation Services and the Interrupt Handler. Foundation Services **must never** depend on Action Services or Entry Points. Within Foundation, F2 must never depend on F3 or F4: anything that needs a derived value belongs in F3 or above.
* **Acyclic Structure:** Dependencies within the same tier or across layers must remain strictly acyclic to prevent circular reference bottlenecks.
* **Immutability of Queries:** Query services and repositories maintain a strict boundary—queries inspect state but never mutate it. Registration and other writes live in separate services, never in a query service.
* **Public API:** Public services are thin adapters (look up by ID, call an internal service). They hold no logic of their own.