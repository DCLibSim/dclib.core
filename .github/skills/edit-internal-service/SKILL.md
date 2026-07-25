---
name: edit-internal-service
description: Guidelines for modifying existing internal services in DCLib.Core.Rules
---

# Edit Internal Service

## Purpose
Modify an existing internal/private service in the DCLib.Core.Rules project while maintaining code consistency and architectural integrity.

## Architecture: Two Interfaces Pattern
Remember that services have two interface layers:
1. **Internal Interface** - In DCLib.Core.Rules, uses full records
2. **Public Interface** - In DCLib.Core.Rules.Abstractions, uses IDs

When editing services, ensure changes are consistent across both interfaces.

## Visibility Principle: All Implementations Are Internal
**All service implementations must be `internal sealed` classes**, NOT public.
Changes to internal services should:
- Maintain the `internal sealed` visibility
- Never expose implementation details
- Update the internal interface if behavior changes
- Update the public interface if public contract changes
- Update ServiceCollectionExtensions.cs if dependencies change
- Update tests accessed via InternalsVisibleTo

## Critical: Mutations Go Through Repositories, Not Direct Property Edits
When modifying code, ensure mutations always go through repositories:

```csharp
// ❌ WRONG - Direct property mutation
var character = this.repository.GetCharacter(id);
character.Health -= damage;  // Side effects!

// ✅ CORRECT - Through repository
var character = this.repository.GetCharacter(id);
var updated = character with { Health = character.Health - damage };
this.repository.UpdateCharacter(updated);
```

If you find direct mutations in the code being edited, refactor them to use the repository pattern.

## Dependency Patterns: Repositories vs. Other Internal Services
Remember the distinction when editing:
- **Repositories** - Use for raw data access, fetching/storing entities
- **Other Services** - Use for business logic and orchestration
- Services can depend on other services at the same layer
- Always add repositories first in dependency order, then services

When modifying dependencies:
1. If adding a repository: Add to repositories section, ensure it's registered in ServiceCollectionExtensions
2. If adding another service: Add after repositories, ensure the service is registered in ServiceCollectionExtensions
3. Update both the constructor AND ServiceCollectionExtensions.cs

Example of correct modification:
```csharp
// Before
internal sealed class AttackService
{
    private readonly IGameFieldRepository gameFieldRepository;
    
    public AttackService(IGameFieldRepository gameFieldRepository)
    {
        this.gameFieldRepository = gameFieldRepository;
    }
}

// After (adding a service dependency)
internal sealed class AttackService
{
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;  // ✅ Added after repos
    
    public AttackService(
        IGameFieldRepository gameFieldRepository,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.gameFieldRepository = gameFieldRepository;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }
}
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

### Dependency Injection Pattern
When modifying constructors:
- Add new dependencies to the constructor parameters
- Assign them to fields in the order they appear in parameters
- Do NOT change the order of existing fields
- Update ServiceCollectionExtensions.cs to pass new dependencies
- Update any internal interface dependencies if they changed

### Visibility Rules
- Keep the implementation `internal sealed`
- If adding new public methods, verify they're part of both interfaces (internal and public)
- Never change internal visibility to public
- Never unseal the class

### XML Documentation
- Update or add comprehensive summaries for public methods being modified
- Document new parameters with `<param>` tags
- Document return values with `<returns>` tags
- Document exceptions with `<exception>` tags if applicable
- Update both internal interface documentation and public interface if applicable

## Architectural Constraints
When modifying services:
- Do NOT introduce circular dependencies between layers
- Do NOT expose internal objects outside the service layer
- Follow the service layering architecture strictly
- Ensure methods still fulfill their documented contracts
- Check that modifications don't break dependent services
- Keep accepting full records in internal interface, not IDs
- Keep accepting only IDs in public interface, not records

## Registration Updates
If dependencies change, update ServiceCollectionExtensions.cs:
```csharp
public static IServiceCollection AddServiceName(this IServiceCollection services)
{
    // Ensure all dependencies are registered before this service
    services.AddDependency();
    services.AddAnotherDependency();
    
    // Register internal interface to internal implementation
    services.AddSingleton<IServiceName, ServiceName>();
    
    // Register public interface (maps to same instance)
    services.AddSingleton<
        DCLib.Core.Rules.Abstractions.Services.ServiceName.IServiceName>(
        sp => sp.GetRequiredService<IServiceName>());
    
    return services;
}
```

## Interface Updates
**Internal Interface** - Update if internal contract changes
```csharp
// In DCLib.Core.Rules/StateServices/
internal interface IAbilityService
{
    // Uses full records
    bool ActivateAbility(GameAbility ability);
}
```

**Public Interface** - Update if public contract changes
```csharp
// In DCLib.Core.Rules.Abstractions/Services/
public interface IAbilityService
{
    // Uses only IDs
    bool ActivateAbility(AbilityId abilityId);
}
```

## Testing Updates
- Tests access internal implementation via InternalsVisibleTo in test project
- Update tests if internal method signatures change
- Update test assertions if behavior changes
- Verify scenario tests through PuzzleHandler still pass using public interface

## Steps
1. Identify the internal service file to modify
2. Review its current responsibilities and dependencies
3. Review both internal and public interfaces (if it has both)
4. Make changes following the style guidelines
5. Keep `internal sealed` visibility
6. Update internal interface if signatures changed
7. Update public interface if public contract changed
8. Update XML documentation for affected methods
9. Update ServiceCollectionExtensions.cs if dependencies changed
10. Update tests accessed via InternalsVisibleTo
11. Run unit tests to verify changes don't break existing behavior
12. Run scenario tests via PuzzleHandler to verify integration
