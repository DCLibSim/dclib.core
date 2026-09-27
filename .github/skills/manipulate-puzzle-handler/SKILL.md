---
name: manipulate-puzzle-handler
description: Guidelines for setting up end-to-end scenario test state in DCLib.Core.Rules.UnitTests without bypassing Services
---

# Test Setup Via Services

## Purpose
Ensure that scenario tests driven through `PuzzleHandler` reach their initial
game state by calling **Services**, not by manipulating repositories
directly. Direct repository manipulation silently skips the downstream
behavior those services are responsible for triggering, which makes a test's
"Arrange" step produce a state the real game could never actually reach.

## Critical: Never Manipulate Repositories Directly to Set Up State
`GameFieldRepository` and `GameCharacterRepository` (and repositories in
general) are raw data access. They persist whatever record they're given -
they do not run triggered abilities, do not update related flags, and do not
enforce the side effects a real game action produces. Calling them directly
from a test's setup code bypasses all of that.

```csharp
// ❌ WRONG - Directly manipulating the repository to "move" a card
var card = gameFieldRepository.GetCard(cardId);
var updated = card with { Zone = Zone.BattleArea };
gameFieldRepository.SaveCard(updated);

// ❌ WRONG - Directly manipulating the repository to "remove" a card from a character
var character = gameCharacterRepository.GetCharacter(characterId);
var updatedCharacter = character with { LinkedCards = character.LinkedCards.Remove(cardId) };
gameCharacterRepository.SaveCharacter(updatedCharacter);

// ✅ CORRECT - Setup goes through the Service responsible for the action
moveZoneService.MoveCard(cardId, Zone.BattleArea);
moveZoneService.RemoveCardFromCharacter(cardId, characterId);
```

Even in test code, a repository call in isolation is a "Direct property
mutation" in the same sense the internal-service skills warn against - it's
just happening in a test's Arrange step instead of production code. The same
rule applies: **mutations go through the layer responsible for them**, and in
scenario tests that means a Service, not a raw repository.

## MoveZoneService Is the Required Path for Zone Moves and Card Removal
This is especially important for two categories of setup:

1. **Moving cards between zones** (hand, battle area, trash, security stack,
   digivolution stack, etc.)
2. **Removing cards from characters** (unlinking a linked card, removing a
   digivolution card from a stack, etc.)

For both, use `MoveZoneService` - never `GameFieldRepository` or
`GameCharacterRepository` directly. `MoveZoneService` exists specifically to
make sure a zone change also triggers whatever downstream repository updates,
flag changes, or triggered abilities a real zone move would cause (e.g.,
updating the character a card was linked to, clearing flags that only make
sense in the old zone, queuing "when this card moves to X" triggers).

```csharp
// ✅ Setting up a card already in the battle area for a test
moveZoneService.MoveCard(cardId, Zone.BattleArea);

// ✅ Setting up a character with one fewer linked card
moveZoneService.RemoveCardFromCharacter(linkedCardId, characterId);
```

If a scenario needs a card to already be in a particular zone or already
removed from a character before the test's Act step runs, reach for
`MoveZoneService` in the Arrange step exactly as you would in production
code - do not shortcut it with a repository call just because "it's only
test setup."

## When a Repository Call in a Test Is Acceptable
Repositories may still be used directly in tests, but only for:
- **Reading** state to assert against in the Assert step (e.g.,
  `gameFieldRepository.GetCard(cardId)` to check the final zone)
- **Seeding data that has no corresponding action to model** - e.g., initial
  card definitions or reference data that isn't the product of any in-game
  action

If you're unsure whether a piece of setup corresponds to a real in-game
action, assume it does and look for the Service that performs it before
falling back to a repository call.

## Decision Rule
When writing the Arrange step of a scenario test, ask: *"What service would
the game itself call to reach this state?"*
- Moving a card to a different zone → `MoveZoneService.MoveCard`
- Removing a card from a character (unlink, un-stack) → `MoveZoneService.RemoveCardFromCharacter`
- Any other state change → look for the State Service or Atomic Action that
  owns that mutation before touching a repository; only use a repository
  directly for pure reference-data seeding or for reading final state to
  assert on

## Testing Pattern (Updated)
1. **Clarify**: Ask the developer what scenario should be tested
2. **Setup**: Initialize game state through `PuzzleHandler` **and the
   Services it depends on** (e.g., `MoveZoneService`) based on requirements -
   never through direct repository writes
3. **Execute**: Drive game actions through `PuzzleHandler` to reproduce the
   scenario
4. **Validate**: Assert final state matches the developer's stated
   expectations - repository reads are fine here
5. **Document**: Include comments explaining the developer's requirement and
   which Service was used to reach the starting state

## Example
```csharp
[Test]
public void CardRemovedFromCharacter_TriggeredAbilityFires()
{
    // Scenario (per developer): Removing a linked card from a character
    // should fire its "on remove" triggered ability.

    // Arrange: Set up game state through Services, not repositories directly
    var game = InitializeGameWithCharacterAndLinkedCard(out var characterId, out var linkedCardId);

    // Act: Perform the removal through the Service responsible for it
    moveZoneService.RemoveCardFromCharacter(linkedCardId, characterId);

    // Assert: Verify the triggered ability fired as expected
    Assert.That(game.WasTriggeredAbilityQueued(linkedCardId), Is.True);
}
```

## Code Quality Checklist
- [ ] No test's Arrange step calls `GameFieldRepository` or
  `GameCharacterRepository` to mutate state
- [ ] All zone moves and card removals from characters go through
  `MoveZoneService`
- [ ] Any other state-setup mutation goes through the Service that owns it,
  not a repository
- [ ] Repository calls in the test are limited to reference-data seeding or
  to reading state for assertions
- [ ] Test still uses `PuzzleHandler` as the primary driver for the scenario
  being tested (the Act step)
- [ ] Comments explain both the developer's requirement and which Service
  was used to reach the starting state