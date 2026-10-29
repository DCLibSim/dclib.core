---
name: create-public-service
description: Create an Ability Engine facing service contract.
---

# Purpose

Public services exist only for Ability Engine access.

They are not general-purpose APIs.

# Rules

Public services perform exactly two operations:

1. Resolve records from repositories.
2. Delegate to internal services.

No business logic belongs in public services.

# Public Contract

- Accept IDs only.
- Return IDs, enums, primitives, or public DTOs.
- Never expose internal records.
- Use comprehensive XML documentation.

# Interface Standards

- Public interface
- File-scoped namespace
- PascalCase methods
- camelCase parameters

# Example

```csharp
public interface IAbilityService
{
    bool ActivateAbility(AbilityId abilityId);
}
```

# Validation

- Ability Engine requires the service.
- No internal records appear in the contract.
- No business logic is exposed.
- Any required models live in Models/.
