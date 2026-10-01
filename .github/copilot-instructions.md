# Copilot Instructions - DCLib

These instructions guide code review and code generation for this
repository. DCLib is split into three areas with a strict layering
architecture; most review feedback should come from checking a change
against the rules below.

## Project Layout
- `DCLib.Core.Data` - card/game data models and repositories (foundation
  layer, no business logic)
- `DCLib.Core.Rules` - the rules engine: internal services, repositories,
  and the public adapter layer
- `DCLib.Core.Rules.Abstractions` - public, ID-based interfaces exposed to
  the Ability Coding Engine (Lua/C#)
- `DCLib.Core.Rules.UnitTests` - end-to-end scenario tests driven through
  `PuzzleHandler`

## Architectural Layering (flag any violation)
```
Game Handler / Puzzle Handler   (orchestration only)
        ↓
Public API (Abstractions)       (ID-based, public interfaces)
        ↓
Gameplay / Entity Services      (full records, internal interfaces)
   Query Services → State Services → Atomic Actions
        ↓
Repositories                    (raw data persistence)
```
- Query Services: read-only, may call repositories and other query services.
  Flag a query service that mutates state.
- State Services: may call repositories, other state services, and query
  services.
- Atomic Action Services: directly manipulate repositories; typically called
  by state services.
- Flag any dependency that points "up" the layering (e.g., a repository
  depending on a service) or any circular dependency between services.

## Rule 1: Mutations Always Go Through Repositories
Flag any direct mutation of a record/class property outside a repository
call - this is the single most common violation to catch.

```csharp
// ❌ Flag this
character.Health -= damage;

// ✅ Expect this instead
var updated = character with { Health = character.Health - damage };
characterRepository.UpdateCharacter(updated);
```
This applies everywhere, including test setup code (see Rule 4).

## Rule 2: All Service Implementations Are `internal sealed`
- Flag any service implementation that is `public` or not `sealed`, except
  the thin public adapter classes described in Rule 3.
- Flag any internal implementation detail (a class, not just members)
  exposed outside its service layer.

## Rule 3: Two/Three-Layer Interface Pattern
- **Internal interface** (DCLib.Core.Rules) - accepts full records
  (`GameCard`, `GameCharacter`, `GameAbility`, etc.). Flag an internal
  interface method that accepts or returns only IDs where a record would be
  expected.
- **Public interface** (DCLib.Core.Rules.Abstractions) - accepts and returns
  only IDs and primitives. Flag any public interface method that leaks an
  internal record type.
- **Public implementation**, when one exists, must be a thin adapter: (1)
  look up the record from a repository by ID, (2) call the internal service.
  Flag any business logic, looping, or orchestration inside a public
  adapter class - that belongs in the internal service.

## Rule 4: Dependency Injection Order and Registration
- Constructors list repositories first, then other services, and fields are
  assigned in that same order. Flag reordering of existing fields when a new
  dependency is added.
- Any new repository or service dependency must be registered in
  `ServiceCollectionExtensions.cs`, with dependencies registered before the
  service that consumes them. Flag a PR that adds a constructor dependency
  without a matching registration change.
- Flag services registered as `public` in DI when only an internal interface
  should be exposed, and vice versa for services meant to back a public
  adapter.

## Rule 5: Ability Registration (`AbilityService`)
Abilities are built in two phases and must stay in that order:
1. **Build phase**: `CreateAbility(sourceCardId)` returns an `abilityId`;
   every `Set*` call (`SetAbilityType`, `SetAbilityTypeModifier`,
   `SetTargetLocation`, `SetLocation`, `SetEffect`, `SetCondition`,
   `SetTarget`, `SetValue`, etc.) configures that ability by id only.
2. **Commit phase**: `RegisterAbility(abilityId, handler)` is called exactly
   once, last, after configuration is complete.

Flag:
- `RegisterAbility` called before all `Set*` calls for that ability, or
  called more than once for the same ability
- The wrong `AbilityTypeModifier` / handler pairing:

| Ability attached to... | Modifier includes | Registered Handler |
|---|---|---|
| Digivolution card underneath a character (inherited) | `Inherited` | the digivolution card |
| Card active only while top card of a character | `Character` | the top card |
| Linked card active only while linked | `Link` | the linked card |
| Directly on a character or player | *(none of the above)* | the character/player |

- A **continuous** ability that calls `SetTarget` without also including
  `AbilityTypeModifier.Field`
- A continuous ability that includes `Field` but has no `SetTarget` and is
  not a documented exception (see below) - `Field` is then unnecessary
- `DuplicateAbility` types: only flag a missing `Field` modifier if the
  duplication is meant to reach characters other than the one it's
  registered on; `DuplicateAbility` does not need `SetTarget` to justify
  `Field` - this is a documented exception to the general rule above

## Rule 6: Scenario Tests Must Not Bypass Services
Scenario tests (`DCLib.Core.Rules.UnitTests`) drive their **Act** step
through `PuzzleHandler`. Flag any test whose **Arrange** step calls a
repository directly to mutate state instead of calling the Service
responsible for that action - this skips triggered abilities, flag updates,
and other side effects a real game action would cause.

Specifically:
- **Zone moves** (hand, battle area, trash, security stack, digivolution
  stack, etc.) and **removing a card from a character** (unlinking, removing
  a digivolution card from a stack) must go through `MoveZoneService`. Flag
  any direct call to `GameFieldRepository` or `GameCharacterRepository` for
  these operations, in test code or production code.
- Direct repository calls in a test are acceptable only for (a) reading
  state to assert on, or (b) seeding reference data that has no
  corresponding in-game action.
- Flag a scenario test that was added without evidence the developer's exact
  scenario and expected outcome were clarified first (see the test comment -
  it should state the developer's requirement, not an assumption).
- Flag test names that don't follow
  `[ScenarioDescription]_[Expected]()`.

## Rule 7: Documentation
- Flag any new or modified public or internal service method without XML
  documentation (`<summary>`, `<param>`, `<returns>`, `<exception>` where
  applicable).
- Flag data models (`DCLib.Core.Data`) that carry business logic instead of
  being simple, focused, immutable records.

## Build & CI Expectations
- The build treats warnings as errors (`/p:TreatWarningsAsErrors`) - flag
  any change that would introduce a compiler warning.
- `dotnet build` and `dotnet test` both run from `src/` on every push and PR
  to `main` - flag a PR that doesn't build or whose tests don't pass.

## PR Checklist Alignment
When reviewing, confirm the PR template's checklist is actually true, not
just checked:
- Tests were added for the change (unit and/or scenario/E2E, per Rule 6)
- New/changed code is commented, especially multi-step or non-obvious logic
- No new compiler warnings
- Documentation (including this file, if architecture changed) was updated
  alongside the code

## Quick Reference: Common Flags
- `character.Property = value;` or `card.Property -= x;` anywhere → Rule 1
- `public class ...Service` (not sealed, not adapter) → Rule 2
- Internal interface method taking an ID instead of a record, or public
  interface method taking a record → Rule 3
- New constructor parameter with no `ServiceCollectionExtensions.cs` change → Rule 4
- `RegisterAbility` not last, or called twice → Rule 5
- `SetTarget` without `AbilityTypeModifier.Field` on a continuous ability → Rule 5
- `gameFieldRepository.SaveCard(...)` / `gameCharacterRepository.SaveCharacter(...)`
  in test Arrange code for a zone move or card removal → Rule 6
- Missing XML docs on a new public/internal method → Rule 7
