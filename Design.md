# Gameplay Services
```mermaid
classDiagram
%% Orchestration / Rules
    class GameService {
        +startGame()
        +endGame()
        +interpretPlayerAction(action)
        +watch()
    }

    class GameplayService {
        +processTurn(player)
        +activateAbility(action)
        +attack()
        +digivolveCard()
        +playCard()
        +assignAbilities(card)
        +executeAbility(abilityId)
    }

%% Repositories
    class GameCardRepository {
        +createCard(attributes)
        +modifyCard(id, newAttributes)
        +getCard(id)
    }

    class GameInstanceRepository {
        +createInstance(type, attributes)
        +getInstance(id)
        +deleteInstance(id)
    }

    class AbilityRepository {
        +createAbility(attributes)
        +getAbility(id)
    }

    class FieldRepository {
        +moveCard(cardId, fromZone, toZone)
        +getZoneContents(zoneId)
    }

%% Domain Entities (with bidirectional IDs)
    class GameCard {
        +Id
        +Name
        +AssignedAbilityIds
    }

    class GameInstance {
        +Id
        +Name
        +AssignedAbilityIds
    }

    class Ability {
        +Id
        +GameCardId
        +GameInstanceId
    }

    class Field {
        +Zones
        +CardPositions
    }

%% Dependencies / Relationships
    GameService --> GameplayService : orchestrates
    GameplayService --> GameCardRepository : reads/writes
    GameplayService --> GameInstanceRepository : reads/writes
    GameplayService --> AbilityRepository : reads/writes
    GameplayService --> FieldRepository : reads/writes

    GameInstance --> GameCard : contains (via ContainedCardIds)
    GameCard --> Ability : owns (via AssignedAbilityIds)
    GameInstance --> Ability : owns (AssignedAbilityIds)
    Ability --> GameCard : parentId
    Ability --> GameInstance : parentId
    Field --> GameCard : contains (via card IDs)
    Field --> GameInstance : contains (via instance IDs)
```

## Gameplay Service
The gameplay service is the overall component responsible for evaluating the rules of the game and manges the following services:
* Game Field Service
* Instance Service
* Game Card Service
* Ability Service

## Game Field Service
The Game Field Services manages the areas in which cards exist and move between for a single player. This includes zones such as the player's hand, deck, trash, and the play (battle + breeding) area. It ensures that cards are properly tracked and that their states are updated as they move through different zones.

## Instance Service
The instance service is responsible for managing individual play area instances. Each instance represents either a Digimon or Tamer. It is also responsible for creating and managing each instance.

## Game Card Service
The game card service handles the creation, modification, and management of cards within the game. It ensures that cards are properly instantiated with their attributes and abilities, and it manages any changes to card states during gameplay.

## Ability Service
The ability service manages the abilities associated with cards. It is responsible for creating, managing, and retrieving the abilities associated with a card or card(s).

# Lua Classes/Services
```mermaid
classDiagram
    class LuaCard { }
    
    class LuaInstance { }
    
    class LuaAbility { }
    
    class LuaField { }
    
    class LuaGame { }

    class GameplayService { }

    class FieldService { }

    class InstanceService { }

    class CardService { }

    class AbilityService { }
    
    LuaGame --> GameplayService : uses
    LuaInstance --> InstanceService : uses
    LuaInstance --> CardService : uses
    LuaInstance --> AbilityService : uses
    LuaCard --> AbilityService : uses
    LuaCard --> CardService : uses
    LuaField --> FieldService : uses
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