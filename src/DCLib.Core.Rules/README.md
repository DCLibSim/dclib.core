# DCLib.Core.Rules

`DCLib.Core.Rules` is the Digimon Card Game rules engine class library. It is responsible for maintaining the live game state, evaluating core rules, calculating effective card and character values, managing abilities/effects, and resolving game actions.

## High-Level Architecture

The engine is organized into distinct, predictable tiers to maintain a clear separation of concerns, enforce unidirectional dependencies, and keep services easily testable in isolation:

:::mermaid
flowchart TB
    subgraph ENTRY["Entry Points & Adapters"]
        direction LR
        PH["PuzzleHandler"]
        API["Public API"]
        GH["GameHandler"]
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
        F4["F4 · Ability Activation"]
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
* **F2 (Ability & Effect State):** Manages applied effects, triggered queues, manual/quick abilities, and procedures.
* **F3 (Derived Queries):** Computes effective card and character properties by combining base data with active effects.
* **F4 (Ability Activation):** Validates activation conditions, checks restrictions, and executes ability operations.

### 2. Action Services (A0 – A2)

* **A0 (Atomic Actions):** Fundamental, low-level state changes (e.g., moving cards, updating memory).
* **A1 (Gameplay Rules):** Coordinates atomic actions to execute complex rules and sequences (e.g., attacks, playing cards, turn phases).
* **A2 (Player Actions):** Facade representing explicit, player-selected choices.

### 3. Entry Points & Interrupt Handling

* **Entry Points (`PuzzleHandler`, `GameHandler`, Public API):** Adapters exposed to external callers, scripts, and tests to orchestrate game setup and execution flows.
* **Interrupt Handler:** Manages the inner resolution loop when actions pause for interrupts, keeping control flow cleanly isolated from core atomic logic.

## Dependency Principles

* **Directionality:** Action Services may depend on Foundation Services and the Interrupt Handler. Foundation Services **must never** depend on Action Services or Entry Points.
* **Acyclic Structure:** Dependencies within the same tier or across layers must remain strictly acyclic to prevent circular reference bottlenecks.
* **Immutability of Queries:** Query services and repositories maintain a strict boundary—queries inspect state but never mutate it.
