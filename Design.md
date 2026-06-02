# Solution-Level Architecture
```mermaid
graph TD
    UIClient["UI Client"]
    Server["Server"]
    GameServices["Gameplay Services"]
    EffectScripts["Effect Scripts"]
    CardData["Card Data Library"]
    GameAbstractions["Gameplay API Services"]
    DataLibrary["Data Library"]

    UIClient -->|network| Server
    Server --> GameServices
    Server --> EffectScripts
    Server --> CardData
    GameServices --> GameAbstractions
    EffectScripts --> GameAbstractions
    GameAbstractions --> DataLibrary
    CardData --> DataLibrary
```

# Internal Service Layering
As the internal service implementations are complex, and require various dependencies on each other. We require designing a layering system to avoid accidental circular dependencies and to ensure that the services are properly decoupled. The layering system is as follows:
1. Game Handler/Puzzle Handler (Top Layer)
2. Public API (Lua Implmentations, only exposes IDs instead of internal objects)
3. Gameplay Services
4. Entity Services
   1. Entity Query Services
   2. Entity State Services (manipulates the state of entities)
5. Repositories (Bottom Layer)

Additionally:
- The Public API is **not used by the Puzzle Handler**
- Gameplay Services and below are considered **internal engine layers**
- The Puzzle Handler interacts only with Gameplay Services

## 1. Game Handler / Puzzle Handler (Top Layer)
### Game Execution Orchestrator

The Puzzle Handler is the top-level execution system responsible for driving the entire game flow. It orchestrates gameplay sequences such as turns, phases, and scripted scenarios, and coordinates the execution of Gameplay Services. It does not implement rules or manage state directly, and it remains fully decoupled from persistence and internal entity structures.

---

## 2. Public API (Lua Implementation Layer)
### External Scripting Interface (ID-Based Access Only)

The Public API provides a controlled external interface for Lua scripts. It exposes game functionality using only entity IDs and primitive data types, ensuring that no internal objects or references are leaked outside the engine. This layer acts as a sandboxed boundary for external interaction and routes requests into internal Gameplay or Entity Services.

---

## 3. Gameplay Services
### Core Rules and Game Mechanics Execution Layer

Gameplay Services implement the core rules of the game and define how actions are resolved. This includes combat resolution, turn progression, triggers, effects, and other game mechanics. These services coordinate Entity Services to read and mutate state but do not directly access repositories or expose internal data structures externally.

---

## 4. Entity Services
### Domain State Ownership and Entity Interaction Layer

Entity Services are responsible for managing the authoritative state of domain entities such as Characters and Cards. They ensure consistency across entity data and related structures, and act as the primary interface for reading and modifying entity state. They are split into Query and State responsibilities to separate read-only traversal from mutation logic.

---

### 4.1 Entity Query Services
#### Read-Only Entity Traversal and State Projection Layer

Entity Query Services provide read-only access to entity data and relationships. They are responsible for traversing and aggregating game state across multiple entities, such as retrieving all cards in a zone or resolving ownership chains. These services do not modify state and may compose multiple Entity State Services and repositories to build projections of the current game state.

---

### 4.2 Entity State Services
#### Entity State Mutation and Consistency Management Layer

Entity State Services are responsible for authoritative mutation of entity state and maintaining consistency between related data sources. This includes updating entity attributes, managing relationships, and synchronizing with supporting systems such as spatial indexes. These services may coordinate multiple repositories to ensure state integrity but do not implement gameplay rules.

---

## 5. Repositories (Bottom Layer)
## Raw Data Storage and Persistence Layer

Repositories are the lowest-level persistence layer responsible for storing and retrieving raw entity data. They provide basic CRUD operations and simple indexing capabilities without containing any game logic, validation rules, or cross-entity orchestration. They serve as the foundation upon which all higher-level services operate.

# Lua Classes/Services
```mermaid
classDiagram
    class LuaCard { }
    
    class LuaInstance { }
    
    class LuaAbility { }
    
    class LuaGame { }

    class GameStateService { }

    class FieldService { }

    class InstanceService { }

    class CardService { }

    class AbilityService { }
    
    LuaGame --> GameStateService : uses
    LuaInstance --> InstanceService : uses
    LuaInstance --> CardService : uses
    LuaInstance --> AbilityService : uses
    LuaCard --> AbilityService : uses
    LuaCard --> CardService : uses
    LuaAbility --> AbilityService : uses
    LuaAbility --> CardService : uses
    LuaAbility --> InstanceService : uses
```
The lua classes are a set of objects that we wish to represent in lua and what functions they have, these lua classes will consume the above services.

## Lua Card
Represents a card in the game, encapsulating its properties and behaviors.

## Lua Instance
Represents an instance of a card in play, such as a Digimon or Tamer, with its unique state and attributes.

## Lua Ability
Represents an ability that a card can have, including its effects and activation conditions.

## Lua Field
Represents the game field, managing zones and the placement of cards within those zones.

## Lua Game
Represents the overall game state, managing players, turns, and game flow.