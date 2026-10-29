---
name: query-applied-effect-state
description: Determine which continuous abilities currently affect a card, character, or player, and choose the correct applied-effect query method.
---

# Applied Effect Service

Use `IAppliedEffectService` when reading active continuous effects.

The service is the authoritative source for:

- Active continuous abilities
- Applied effects
- Effect ordering
- Evaluated ability values

Do not recreate this logic elsewhere.

# Choosing The Correct Method

## GetAppliedEffectsFor*

Use when:

- Multiple effects stack
- Multiple effects contribute to the outcome
- Rules define their own priority system

Examples:

- DP modifiers
- Memory modifiers
- Cost changes
- Highest value wins
- Lowest value wins
- Layer-based resolution

```csharp
GetAppliedEffectsForCard(...)
GetAppliedEffectsForCharacter(...)
GetAppliedEffectsForPlayer(...)
```

Rule:

> If multiple effects may matter, get all effects.

---

## GetLastAppliedEffectsFor*

Use when:

- Newest applied effect wins
- Effects overwrite previous effects

```csharp
GetLastAppliedEffectsForCard(...)
GetLastAppliedEffectsForCharacter(...)
GetLastAppliedEffectsForPlayer(...)
```

Rule:

> If only the latest effect matters, get the last applied effect.

---

## IsActive

Use when checking if a specific registered ability is currently active.

```csharp
IsActive(...)
```

---

## GetAbilityValue

Use when reading an evaluated ability value.

Never call `Ability.Value` directly.

```csharp
GetAbilityValue(...)
```

# Common Mistakes

Do not:

- Assume newest effect wins
- Use `GetLastAppliedEffectsFor*` for stacking effects
- Re-evaluate `Ability.Value`
- Cache applied-effect results
- Implement custom active-effect tracking

# Quick Reference

| Requirement | Method |
|-------------|---------|
| Effect exists | `GetAppliedEffectsFor*().Any()` |
| Effects stack | `GetAppliedEffectsFor*()` |
| Rules decide priority | `GetAppliedEffectsFor*()` |
| Newest effect wins | `GetLastAppliedEffectsFor*()` |
| Is ability active | `IsActive()` |
| Get evaluated value | `GetAbilityValue()` |