---
name: create-internal-service
description: Guidelines for creating sealed internal services in DCLib.Core.Rules
---

# Create Internal Service

## Purpose
Create a new internal/private service in the DCLib.Core.Rules project following the established architecture and patterns.

## Location
Internal services are located in:
- `src/DCLib.Core.Rules/StateServices/` - For state mutation services
- `src/DCLib.Core.Rules/FieldQueryUtilities/` - For read-only query services
- `src/DCLib.Core.Rules/Repositories/` - For data persistence services
- `src/DCLib.Core.Rules/AtomicActions/` - For atomic action services

Internal interfaces (for inter-service communication within DCLib.Core.Rules) are located in:
- `src/DCLib.Core.Rules/[ServiceFolder]/` - Interface in same folder as implementation

## Visibility Principle: All Implementations Are Internal
**All service implementations must be `internal sealed` classes**, NOT public.
**Services are accessed ONLY through:**
1. **Dependency Injection** - Registered in ServiceCollectionExtensions
2. **Internal Interfaces** - IAbilityService, IGameStateService, etc. in DCLib.Core.Rules
3. **Public Interfaces** - IAbilityService, etc. in Abstractions (boundary layer)
4. **InternalsVisibleTo** - Test projects access internals via assembly attribute

This ensures:
- Implementation details are hidden and never directly referenced
- Dependency injection is the only way to get service instances
- Tests can access internals without breaking encapsulation
- Clear separation between public contract and private implementation

## Interface Distinction

### Internal Interfaces (in DCLib.Core.Rules)
- Used for communication between internal services
- Accept full records (GameCard, GameCharacter, GameAbility, etc.)
- Located in same folder as implementation
- Sealed or internal implementation
- Example: `internal interface IAbilityService` in StateServices/

### Public Interfaces (in DCLib.Core.Rules.Abstractions)
- Used for external exposure to higher layers
- Accept only IDs (GameCharacterId, GameCardId, etc.)
- Located in Abstractions/Services/
- Will have `internal sealed` implementation in DCLib.Core.Rules

## Design Principle: Use Full Records, Not IDs
**Internal services work with complete domain records** (GameCard, GameCharacter, GameAbility, etc.), not IDs.
This allows:
- Direct access to all properties and relationships
- Efficient operations without repository lookups
- Strong type safety and compile-time validation
- Clear data flow through the internal layers

Internal services should:
- Accept full record parameters (GameCard, GameCharacter, GameAbility, etc.)
- Return full records when appropriate
- Use IDs only when exposed through public interfaces

## Critical: Mutations Go Through Repositories, Not Direct Property Edits
**NEVER directly modify record/class instance properties** because it causes side effects and bypasses persistence.

```csharp
// ❌ WRONG - Direct property mutation
var character = repository.GetCharacter(id);
character.Health -= 5;  // Not persisted! Side effects!

// ✅ CORRECT - Mutate through repository
var character = repository.GetCharacter(id);
var updated = character with { Health = character.Health - 5 };
repository.UpdateCharacter(updated);
```

Why this matters:
- Direct mutations aren't persisted to the repository
- Other services may still have old references
- State becomes inconsistent
- Difficult to track what changed
- Breaks transaction integrity

Always:
1. Get the current record from the repository
2. Create a new record with the changes (using `with` expression for records)
3. Pass the updated record back to the repository
4. Let the repository handle persistence

## Dependency Patterns: Repositories vs. Other Internal Services

### When to Use Repositories
Inject repositories when you need **raw data access and mutations**:
- Fetching entity data (GameCard, GameCharacter)
- **Modifying and persisting state changes**
- Direct CRUD operations
- Repositories are in the bottom layer of the architecture

**CRITICAL: All mutations must go through the repository, NOT direct property edits**

```csharp
internal sealed class CardQueryService
{
    private readonly IGameCardRepository gameCardRepository;  // ✅ Correct
    
    public CardQueryService(IGameCardRepository gameCardRepository)
    {
        this.gameCardRepository = gameCardRepository;
    }
    
    public GameCard GetCard(GameCardId cardId)
    {
        return gameCardRepository.GetCardById(cardId);  // Raw data fetch - OK
    }
}

internal sealed class AttackService
{
    private readonly IGameCharacterRepository characterRepository;
    
    public void DamageCharacter(GameCharacter character, int damage)
    {
        // ❌ WRONG - Direct mutation (causes side effects, not persisted)
        // character.Health -= damage;
        
        // ✅ CORRECT - Create updated record and persist through repository
        var updated = character with { Health = character.Health - damage };
        characterRepository.UpdateCharacter(updated);
    }
    
    public void SuspendCharacter(GameCharacter character)
    {
        // ✅ CORRECT - Use record's `with` expression for immutable updates
        var updated = character with { Suspended = Position.Suspended };
        characterRepository.UpdateCharacter(updated);
    }
}
```

### When to Use Other Internal Services
Inject other internal services when you need **business logic or orchestration**:
- Triggering effects or abilities
- Executing complex game rules
- Coordinating multiple operations
- Services can depend on other services at the same layer

```csharp
internal sealed class AttackService
{
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;  // ✅ Correct
    private readonly IGameFieldRepository gameFieldRepository;  // ✅ Also correct
    
    public AttackService(
        ITriggeredAbilityStackService triggeredAbilityStackService,
        IGameFieldRepository gameFieldRepository)
    {
        this.triggeredAbilityStackService = triggeredAbilityStackService;
        this.gameFieldRepository = gameFieldRepository;
    }
}
```

### Service Dependency Rules
1. **Query Services** → Repositories + Other Query Services
   - Query services read data efficiently
   - Can call other query services
   - Should NOT modify state (use State Services instead)

2. **State Services** → Repositories + Other State Services + Query Services
   - State services modify game state
   - Can call other state services for complex operations
   - Can call query services to read state
   - Example: AttackService calls CharacterQueryService to get data, then modifies it

3. **Atomic Action Services** → Repositories
   - Atomic actions are low-level mutations
   - Should directly manipulate repositories
   - Typically called by state services

### Layering Example
```
AttackService (State Service)
├── Uses: ITriggeredAbilityStackService (State Service)
├── Uses: CharacterQueryService (Query Service)
├── Uses: IGameFieldRepository (Repository)
└── Uses: IGameStateRepository (Repository)

CharacterQueryService (Query Service)
├── Uses: IGameCharacterRepository (Repository)
└── Uses: IGameFieldRepository (Repository)

AtomicActionService (Atomic Action Service)
├── Uses: IGameCardRepository (Repository)
├── Uses: IGameCharacterRepository (Repository)
└── Uses: IGameFieldRepository (Repository)
```

## Code Style Guidelines

### Naming Conventions
- **Classes**: PascalCase, sealed internal classes (e.g., `AttackService`, `CharacterQueryService`)
- **Interfaces**: PrefixedI (e.g., `IAbilityService`, `IGameFieldRepository`)
- **Fields**: camelCase with `private readonly` and `this.` prefix (e.g., `this.atomicActionService`)
- **Methods**: PascalCase for public methods
- **Parameters**: camelCase

### Class Structure
1. Sealed internal class declaration
2. Private readonly fields for dependencies
3. XML documentation on class and public methods
4. Constructor with dependency injection (assign fields in order)
5. Public methods (grouped by responsibility)
6. Private helper methods

### Visibility Rules
```csharp
// CORRECT - Internal sealed implementation with internal interface
internal interface IAbilityService
{
    bool ActivateAbility(GameAbility ability);
}

internal sealed class AbilityService : IAbilityService
{
    // Implement the internal interface
}

// AVOID - Public implementation
public class AbilityService : IAbilityService  // WRONG!
{
}

// AVOID - Public but unsealed
internal class AbilityService : IAbilityService  // WRONG!
{
}
```

### Dependency Injection Pattern
```csharp
internal sealed class ServiceName
{
    // Repositories first
    private readonly IRepository repository;
    // Then other services
    private readonly IAnotherService service;

    public ServiceName(
        IRepository repository,
        IAnotherService service)
    {
        this.repository = repository;
        this.service = service;
    }
}
```

### Registration Pattern
In ServiceCollectionExtensions.cs:
```csharp
public static IServiceCollection AddServiceName(this IServiceCollection services)
{
    // Register dependencies first
    services.AddRepositories();
    services.AddOtherServices();
    
    // Register internal interface to internal implementation
    services.AddSingleton<IServiceName, ServiceName>();
    return services;
}
```

### Using Statements
- Group system namespaces first
- Then DCLib namespaces
- Use file-scoped namespaces: `namespace DCLib.Core.Rules.ServiceType;`

### XML Documentation
- Provide comprehensive summaries for public methods
- Document parameters with `<param>` tags
- Document return values with `<returns>` tags
- Document exceptions with `<exception>` tags if applicable

## Architectural Layering
Follow the service layering architecture:
1. **Game Handler/Puzzle Handler** (Top Layer) - Orchestration only
2. **Public API** - Lua scripting interface (ID-based, public interfaces from Abstractions)
3. **Gameplay Services** - Core rules implementation (use full records, internal interfaces)
4. **Entity Services** - State management (use full records, internal interfaces)
5. **Repositories** (Bottom Layer) - Raw data persistence

## Testing Access
Test projects access internal implementations via InternalsVisibleTo:
- Add to AssemblyInfo.cs: `[assembly: InternalsVisibleTo("DCLib.Core.Rules.UnitTests")]`
- Tests can then directly instantiate and test internal service implementations
- PuzzleHandler tests access services through normal DI and public interfaces

## Steps
1. Determine the service type and location
2. Identify dependencies: repositories (bottom layer) and other services (same layer)
3. Create an internal interface (if not existing) in DCLib.Core.Rules
4. Create an internal sealed class implementing the interface
5. Accept full records as parameters
6. Follow the style guidelines above
7. Register in ServiceCollectionExtensions.cs (repository and service dependencies)
8. If exposing to higher layers, also create a public interface in Abstractions
9. Verify the service integrates with dependent services and repositories
10. Tests access via InternalsVisibleTo (for unit tests) or through DI (for scenario tests)
