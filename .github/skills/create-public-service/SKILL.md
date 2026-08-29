---
name: create-public-service
description: Guidelines for creating thin adapter services for the Ability Coding Engine
---

# Create Public Service Interface

## Purpose
Create a new public service interface in the DCLib.Core.Rules.Abstractions project that defines the boundary contract exposed **ONLY to the Ability Coding Engine** (Lua/C#). Public services are NOT general-purpose APIs—they are specifically for ability script execution.

## Important Context
Currently existing public services do NOT follow this pattern. The long-term plan is to move most existing public services into internal services. **New public services should only be created when the Ability Coding Engine specifically requires them.**

## Key Principle: Public Services Are Thin Adapters
**Public services contain ONLY two operations:**
1. Get information from repository (map ID to record)
2. Call an internal service with that record

That's it. No business logic, no complex operations, no orchestration.

```csharp
// ✅ CORRECT - Public service is a thin adapter
internal sealed class AbilityService : IAbilityService  // public interface, internal implementation
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityService internalAbilityService;  // internal service
    
    public bool ActivateAbility(AbilityId abilityId)
    {
        // Step 1: Get from repository
        var ability = abilityRepository.GetAbilityById(abilityId);
        if (ability == null) return false;
        
        // Step 2: Call internal service
        return internalAbilityService.ActivateAbility(ability);
    }
}

// ❌ WRONG - Public service with business logic
public sealed class AbilityService : IAbilityService
{
    public bool ActivateAbility(AbilityId abilityId)
    {
        // DON'T do this - business logic should be in internal service
        var ability = repository.GetAbilityById(abilityId);
        
        // Complex logic here - WRONG!
        ability.ActivationCount++;
        foreach (var effect in ability.Effects)
        {
            ProcessEffect(effect);
        }
        
        return true;
    }
}
```

## Architecture: Three Layers
**Services have three layers:**
1. **Public Interface** - In DCLib.Core.Rules.Abstractions, accepts IDs from ability scripts
2. **Public Implementation** - In DCLib.Core.Rules (public sealed class), maps IDs to records via repository, calls internal service
3. **Internal Interface & Implementation** - In DCLib.Core.Rules, contains all business logic

Example:
```
Ability Script (Lua/C#)
    ↓ calls via public interface with IDs
Public IAbilityService.ActivateAbility(abilityId)
    ↓ [Step 1: Get from repository]
Public AbilityService 
    ↓ [Step 2: Call internal service]
Internal IAbilityService.ActivateAbility(ability)
    ↓ [Business logic happens here]
Internal AbilityService (actual implementation with full records)
```

## Location
Public service interfaces are located in:
- `src/DCLib.Core.Rules.Abstractions/Services/` - Service interface definitions ONLY
- Each service type has its own subdirectory with Models/ for related types
- **Note**: DO NOT create implementation classes here

## Visibility Rules
```csharp
// CORRECT - Public interface in Abstractions
namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

public interface IAbilityService
{
    public AbilityId CreateAbility(GameCardId source, AbilityHandler handler);
    public bool ActivateAbility(AbilityId abilityId);
}

// NOT HERE - Implementation is internal sealed in DCLib.Core.Rules
// Internal interface might look like:
// internal interface IAbilityService
// {
//     bool ActivateAbility(GameAbility ability);
// }
```

## Architectural Pattern: IDs In, Records Out (Internally)
**Public service interfaces are the boundary layer** that:
1. **Accept only IDs** as input parameters (GameCharacterId, GameCardId, etc.)
2. **Return only IDs and primitive types** from public contracts
3. **Internally map IDs to records** before delegating to internal services
4. **Hide all internal record types** from external consumers

## Code Style Guidelines

### Naming Conventions
- **Interfaces**: PrefixedI and PascalCase (e.g., `IGameStateService`, `IAbilityService`)
- **Methods**: PascalCase
- **Parameters**: camelCase
- **Return types**: Use public types from Abstractions (IDs, enums, primitives - NOT internal objects)

### Interface Structure
1. File-scoped namespace: `namespace DCLib.Core.Rules.Abstractions.Services.ServiceName;`
2. Using statements grouped (system, then DCLib)
3. XML documentation on interface and all public methods
4. Method signatures only (no implementation)
5. Interface is `public` (not sealed, not internal)

### Method Signatures - Accept IDs, Not Records
```csharp
// CORRECT - Public service interface accepts IDs only
public interface IAbilityService
{
    public AbilityId CreateAbility(GameCardId source, AbilityHandler handler);
    public bool ActivateAbility(AbilityId abilityId);
    public GameCardId? GetSourceCard(AbilityId abilityId);  // Return IDs, not GameCard
}

// AVOID - Don't expose internal records in public interfaces
public interface IAbilityService
{
    public AbilityId CreateAbility(GameCard source, AbilityHandler handler);  // Wrong!
    public bool ActivateAbility(GameAbility ability);  // Wrong!
}
```

### XML Documentation (Comprehensive)
- **Interface**: Describe the overall responsibility
- **Methods**: 
  - Clear summary of what the method does
  - `<param>` tags for all parameters with descriptions
  - `<returns>` tag explaining the return value
  - `<exception>` tags for thrown exceptions
- **Special Notes**: Document any side effects or behavioral expectations

### Design Principles
- **ID-Based Only**: Accept and return IDs (GameCharacterId, GameCardId, etc.), never internal objects
- **No Internal Objects**: Never expose implementation classes or internal structures
- **Single Responsibility**: Each service should have a clear, focused purpose
- **Stateless Operations**: Methods should be pure functions when possible
- **Immutable Returns**: Return immutable collections and types when possible

## Models Subdirectory
If the service requires custom types:
- Create `Services/ServiceName/Models/` subdirectory in Abstractions
- Define public types (enums, records, classes) used by the service
- Use XML documentation on all types and properties
- Keep models simple and focused on the service's public contract
- Never expose internal domain records as part of the public contract

## Implementation Strategy (For Reference)
The implementation will be created as `public sealed` in DCLib.Core.Rules:
- Step 1: Get information from repository using the ID
- Step 2: Call the internal service with that information
- Return the result

```csharp
// In DCLib.Core.Rules.Abstractions/Services/AbilityService/
namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

public interface IAbilityService
{
    public bool ActivateAbility(AbilityId abilityId);
}

// In DCLib.Core.Rules/StateServices/AbilityService.cs
namespace DCLib.Core.Rules.StateServices;

using DCLib.Core.Rules.Abstractions.Services.AbilityService;

// INTERNAL interface with full records
internal interface IAbilityService
{
    bool ActivateAbility(GameAbility ability);
}

// INTERNAL sealed implementation with business logic
internal sealed class InternalAbilityService : IAbilityService
{
    // Actual business logic here
}

// PUBLIC sealed adapter
public sealed class AbilityService : DCLib.Core.Rules.Abstractions.Services.AbilityService.IAbilityService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityService internalAbilityService;
    
    public AbilityService(
        IAbilityRepository abilityRepository,
        IAbilityService internalAbilityService)
    {
        this.abilityRepository = abilityRepository;
        this.internalAbilityService = internalAbilityService;
    }
    
    // Step 1: Get from repository
    // Step 2: Call internal service
    public bool ActivateAbility(AbilityId abilityId)
    {
        var ability = abilityRepository.GetAbilityById(abilityId);
        if (ability == null) return false;
        return internalAbilityService.ActivateAbility(ability);
    }
}

// In ServiceCollectionExtensions.cs
public static IServiceCollection AddAbilityServices(this IServiceCollection services)
{
    // Register internal service
    services.AddSingleton<IAbilityService, InternalAbilityService>();
    
    // Register public adapter
    services.AddSingleton<
        DCLib.Core.Rules.Abstractions.Services.AbilityService.IAbilityService,
        AbilityService>();
    
    return services;
}
```

## Steps
1. Determine the service name and responsibility
2. Create the public interface in Abstractions with comprehensive XML documentation
3. Use ID-based signatures only (no internal records)
4. Create any required Model types in Models/ subdirectory (IDs and primitives only)
5. Verify the interface uses ONLY public IDs and types (no internal objects)
6. DO NOT create the implementation here - that's for the developer creating the internal service
7. Add the interface to the Abstractions project structure
8. The internal interface and implementation will be created in DCLib.Core.Rules
