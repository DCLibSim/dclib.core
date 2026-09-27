---
name: register-ability
description: Guidelines for registering a new ability with AbilityService in DCLib.Core.Rules
---

# Register Ability

## Purpose
Register a new ability through `AbilityService` in the DCLib.Core.Rules project,
choosing the correct `AbilityTypeModifier` and `Registered Handler` for how and
where the ability is attached, while maintaining code consistency and
architectural integrity.

## Architecture: Two Interfaces Pattern
Remember that services have two interface layers:
1. **Internal Interface** - In DCLib.Core.Rules, uses full records
2. **Public Interface** - In DCLib.Core.Rules.Abstractions, uses IDs

When registering abilities from a service, ensure the call sites are consistent
with whichever interface the calling service itself exposes.

## Visibility Principle: All Implementations Are Internal
**All service implementations must be `internal sealed` classes**, NOT public.
A service that registers abilities should:
- Remain `internal sealed`
- Depend on `IAbilityService` like any other internal service dependency
- Never expose the raw ability registration call through the public interface;
  the public interface exposes only the higher-level operation that happens to
  register an ability internally

## The Ability Builder Pattern
Abilities are built up in two phases:

1. **Build phase** - `abilityService.CreateAbility(sourceCardId)` returns an
   `abilityId`. Every subsequent `Set*` call configures that ability by id:
   `SetAbilityType`, `SetAbilityTypeModifier`, `SetTargetLocation`,
   `SetLocation`, `SetEffect`, `SetCondition`, `SetTarget`, `SetValue`, etc.
   None of these calls touch the repository - they only mutate the in-flight
   ability definition.
2. **Commit phase** - `abilityService.RegisterAbility(abilityId, handler)` is
   the single call that persists the ability against its handler through the
   Ability Repository.

```csharp
var copyAbilityId = abilityService.CreateAbility(copySourceCardId);
abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
abilityService.SetAbilityTypeModifier(
    copyAbilityId,
    AbilityTypeModifier.Character | AbilityTypeModifier.Field);
abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
abilityService.SetLocation(copyAbilityId, Location.BattleArea);
abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _, _) => true);
abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedSourceCardId);
abilityService.SetValue(copyAbilityId, (_, _, _, _, _) => 1);
abilityService.RegisterAbility(copyAbilityId, copySourceCardId);
```

### Why the Handler Is Resolved Early but Registered Last
As the developer writing the registration code, you need to know the
Registered Handler from the start - it drives which `AbilityTypeModifier`
values apply and often is the same card passed into `CreateAbility`. But the
handler should only be handed to `RegisterAbility` at the very end:

- Every `Set*` call operates on the `abilityId`, not the handler, so the
  Ability Repository has no reason to be touched until the ability definition
  is complete.
- Calling `RegisterAbility` early (or more than once) would create
  unnecessary Ability Repository writes for an ability that isn't finished
  being configured yet.
- Keeping `RegisterAbility` as the single, final call means the repository
  only ever sees one complete, valid ability - never a partially configured
  one.

```csharp
// ❌ WRONG - handler used to register before the ability is fully configured
var abilityId = abilityService.CreateAbility(sourceCardId);
abilityService.RegisterAbility(abilityId, handler);   // premature repository write
abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
abilityService.SetEffect(abilityId, AppliedEffect.Something);

// ✅ CORRECT - handler resolved early, only passed to RegisterAbility at the end
var abilityId = abilityService.CreateAbility(sourceCardId);
abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
abilityService.SetEffect(abilityId, AppliedEffect.Something);
abilityService.RegisterAbility(abilityId, handler);   // single commit
```

## Choosing the Registered Handler and AbilityTypeModifier
The `Registered Handler` is the record the ability is attached to. The
`AbilityTypeModifier` set tells `AbilityService` how that handler relates to
the character/player it affects. Pick one pattern below based on where the
ability's source card lives. In every pattern, resolve the handler up front,
build the ability through the `Set*` calls, and pass the handler into
`RegisterAbility` only as the final call.

### 1. Inherited Ability (from a digivolution card underneath a character)
Use when the ability comes from a card stacked underneath the current top
card of a character (e.g., a digivolution card whose ability persists up the
stack).

- **AbilityTypeModifier**: include `AbilityTypeModifier.Inherited`
- **Registered Handler**: the digivolution card underneath the character

```csharp
var abilityId = abilityService.CreateAbility(sourceCardId);
abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Inherited);
// ... other Set* calls to fully configure the ability ...
abilityService.RegisterAbility(abilityId, digivolutionCard);
```

### 2. Character-Top-Card Ability (only active while it's the top card)
Use when the ability is attached to a card and should only be active while
that card is the top card of its character.

- **AbilityTypeModifier**: include `AbilityTypeModifier.Character`
- **Registered Handler**: the top card of the character

```csharp
var abilityId = abilityService.CreateAbility(sourceCardId);
abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Character);
// ... other Set* calls to fully configure the ability ...
abilityService.RegisterAbility(abilityId, topCard);
```

### 3. Linked-Card Ability (only active while linked to a character)
Use when the ability is attached to a linked card and should only be active
while that card remains one of the character's linked cards.

- **AbilityTypeModifier**: include `AbilityTypeModifier.Link`
- **Registered Handler**: the linked card of the character

```csharp
var abilityId = abilityService.CreateAbility(sourceCardId);
abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Link);
// ... other Set* calls to fully configure the ability ...
abilityService.RegisterAbility(abilityId, linkedCard);
```

### 4. Direct Ability (registered straight onto a character or player)
Use when the ability belongs directly to a character or a player, with no
card-stack relationship to model.

- **AbilityTypeModifier**: none of the above modifiers are required
- **Registered Handler**: the character or the player itself

```csharp
var abilityId = abilityService.CreateAbility(sourceCardId);
// ... other Set* calls to fully configure the ability ...
abilityService.RegisterAbility(abilityId, character);
```

## Continuous Abilities and SetTarget
For continuous abilities, `AbilityTypeModifier.Field` is generally required
**whenever `SetTarget` is also used**, so the ability can be evaluated across
the field rather than only against the handler it was registered on.

```csharp
// Continuous ability using SetTarget -> needs Field modifier
var abilityId = abilityService.CreateAbility(sourceCardId);
abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
abilityService.SetTarget(abilityId, targetSelector);
// ... remaining Set* calls ...
abilityService.RegisterAbility(abilityId, character);
```

If a continuous ability does **not** use `SetTarget`, `AbilityTypeModifier.Field`
is unnecessary - the ability will only ever apply to the character, player, or
card it was registered onto:

```csharp
// Continuous ability with no SetTarget -> Field modifier not needed
var abilityId = abilityService.CreateAbility(sourceCardId);
abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
// ... remaining Set* calls, no SetTarget, no Field modifier ...
abilityService.RegisterAbility(abilityId, character);
```

Combine `Field` with the other modifiers above as needed - e.g. a continuous,
targeted ability sourced from a linked card uses both `AbilityTypeModifier.Link`
and `AbilityTypeModifier.Field`.

### Exceptions
A small number of continuous ability types (e.g. `DuplicateAbility`) do not
follow the general `SetTarget` rule above - see the `DuplicateAbility` section
below.

## DuplicateAbility: Special Case
For `DuplicateAbility` types, only the `Field` modifier is needed, and only
when the duplication is meant to apply to characters other than the one the
ability is registered on:

```csharp
// DuplicateAbility applying to other characters
var abilityId = abilityService.CreateAbility(sourceCardId);
abilityService.SetEffect(abilityId, AppliedEffect.DuplicateAsStackAbility);
abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
// ... remaining Set* calls ...
abilityService.RegisterAbility(abilityId, character);

// DuplicateAbility applying only to the character it's registered on
var abilityId = abilityService.CreateAbility(sourceCardId);
abilityService.SetEffect(abilityId, AppliedEffect.DuplicateAsStackAbility);
// ... remaining Set* calls, no Field modifier ...
abilityService.RegisterAbility(abilityId, character);
```

`DuplicateAbility` does not require `SetTarget` to justify the `Field`
modifier - treat this as the documented exception to the general continuous
ability rule above.

## Code Style Guidelines

### Naming Conventions
- **Classes**: PascalCase, sealed internal classes (e.g., `AbilityRegistrationService`)
- **Interfaces**: PrefixedI (e.g., `IAbilityService`)
- **Fields**: camelCase with `private readonly` and `this.` prefix (e.g., `this.abilityService`)
- **Methods**: PascalCase for public methods
- **Parameters**: camelCase
- **Local variables**: camelCase, name the id `abilityId` (or a more specific
  name like `copyAbilityId`) to distinguish it from the handler

### Registration Call Structure
1. Resolve the correct Registered Handler (digivolution card, top card, linked
   card, or character/player) via the appropriate repository or service - you
   need to know it up front even though it isn't used yet
2. Call `abilityService.CreateAbility(sourceCardId)` to obtain the `abilityId`
3. Determine the applicable `AbilityTypeModifier` set using the decision rules
   above and call `SetAbilityTypeModifier`
4. Make the remaining `Set*` calls (`SetAbilityType`, `SetTargetLocation`,
   `SetLocation`, `SetEffect`, `SetCondition`, `SetTarget`, `SetValue`, etc.)
   to fully configure the ability - all keyed by `abilityId`, none of them
   touch the repository
5. Call `abilityService.RegisterAbility(abilityId, handler)` last, once the
   ability is fully configured, so the Ability Repository is written to
   exactly once

### XML Documentation
- Document which handler the ability is registered against and why
- Document each `AbilityTypeModifier` included and the condition under which
  the ability remains active (e.g., "active only while this card is the top
  card of its character")
- Document any `SetTarget` call and what it targets

## Architectural Constraints
When registering abilities:
- Do NOT bypass `AbilityService` to attach abilities directly to a record
- Do NOT call `RegisterAbility` more than once for the same ability, and do
  NOT call it before the ability's `Set*` configuration is complete
- Do NOT introduce circular dependencies between layers
- Do NOT expose internal ability records outside the service layer
- Follow the service layering architecture strictly - registration happens in
  Query/State/Atomic services, never in repositories
- Keep accepting full records in the internal interface, not IDs

## Registration Updates
If a new service depends on `IAbilityService`, update
ServiceCollectionExtensions.cs so the dependency is registered before the
consuming service, following the same pattern used for any other internal
service dependency.

## Testing Updates
- Verify scenario tests through PuzzleHandler exercise both the registration
  and the ability's active/inactive states (e.g., top-card swapped out, link
  removed, digivolution stack changed)
- For continuous, targeted abilities, verify `SetTarget` results in the
  correct field-wide effect
- For `DuplicateAbility`, verify the Field modifier is present only when the
  duplication is meant to reach other characters
- Verify the Ability Repository is only written to once per ability (via the
  final `RegisterAbility` call), not once per `Set*` call

## Steps
1. Identify what the ability is attached to: a digivolution card underneath a
   character, the top card of a character, a linked card, or the character/
   player directly
2. Resolve the Registered Handler up front, even though it will only be
   passed into `RegisterAbility` at the end
3. Call `abilityService.CreateAbility(sourceCardId)` to get the `abilityId`
4. Select the `AbilityTypeModifier` set using the decision rules above and
   call `SetAbilityTypeModifier`
5. Determine whether the ability is continuous; if so, determine whether it
   uses `SetTarget` and add `AbilityTypeModifier.Field` accordingly (except
   for the documented `DuplicateAbility` exception)
6. Make the remaining `Set*` calls (`SetAbilityType`, `SetTargetLocation`,
   `SetLocation`, `SetEffect`, `SetCondition`, `SetTarget`, `SetValue`, etc.)
   to fully configure the ability
7. Call `abilityService.RegisterAbility(abilityId, handler)` last, as the
   single call that commits the ability to the Ability Repository
8. Add or update XML documentation explaining the handler and modifiers chosen
9. Update ServiceCollectionExtensions.cs if new dependencies were introduced
10. Update or add unit/scenario tests covering the registration and its
    activation conditions
11. Run unit tests to verify changes don't break existing behavior
12. Run scenario tests via PuzzleHandler to verify integration