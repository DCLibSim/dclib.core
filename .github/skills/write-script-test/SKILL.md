---
name: write-script-test
description: Use whenever asked to write, edit or fix a card's Lua script. The agent never authors card scripts. It writes the test that the developer's script must pass.
---

# Card scripts: write the test, not the script

**Never create, edit or "fix" a card script** (any `.lua` file for a card, such as `ST1-03.lua`, or the shared `Initialise.lua`). Card scripts are written by the developer. If asked to write or change one, say so in one sentence and offer to write the test instead.

The agent's job is to write the test that the script has to satisfy. This is the same test-first approach as `LuaDigivolveShould`, which is written against the desired behaviour rather than the current script.

## Ask first
Do not infer expected behaviour from a script or from the card's rules text. Ask the developer:
1. Which card number, and which ability (or abilities)?
2. What is the starting board (who controls what, which zones, DP, colours, levels)?
3. What should happen, exactly, and what should *not* happen?
4. Any edge cases (wrong colour, wrong level, ability in the wrong location, two copies of the card)?

## Write the test
Put it beside `LuaAgumonDpShould` / `LuaDigivolveShould` in `DCLib.Effects.LuaHost.UnitTests`.
1. Read the developer's script with `EmbeddedScripts.ReadAsync("<number>.lua")` (and `Initialise.lua`). Use them exactly as written. Do not alter them to make the test pass.
2. `LuaPuzzleMockCreator.Create()`, set up the board through `PuzzleHandler`, then `runtime.InitialiseAsync(initialise, { number: script })` and `RegisterCardAbilitiesAsync(cardId, number)` for each copy.
3. Drive the engine with `PuzzleHandler.HandleAsync()` and assert through engine services (for example `ICharacterService.GetDp`) or at the `IGameMessageService` boundary. Do not assert on Lua internals.
4. Name the test `[Scenario]_[Expected]`, and comment the developer's requirement above it.
5. Add an assertion that would fail for a stub (for example a wrong-colour case next to the right-colour case).

## If the script does not exist yet, or the test fails
- No script: write the test anyway. It should fail until the developer supplies the script. Say that the script is missing.
- Failing test: report what failed and what the script would need to do. Do not edit the script. If the failure points at the runtime (a Lua function or converter that does not exist), that is a runtime task. Use `create-lua-function` or `create-lua-converter` after asking the developer.

## Reading scripts (for context only)
- Entry point is `s.initial_function(card)`, until the runtime still on `Card.Define` is migrated.
- `Ability.Register` reads `source`, `handler`, `type`, `modifier`, `location`, `effect`, `value`, `target`. Other keys are currently ignored, so a script that sets one (such as `timing`) may not be doing what it looks like. Mention this to the developer; do not change the script.
- Flags are combined with `|` (Lua 5.4).

## Checklist
- [ ] Developer gave the scenario and expected outcome
- [ ] No `.lua` card script or `Initialise.lua` was created or edited
- [ ] Test uses the script exactly as supplied
- [ ] Test drives `PuzzleHandler` and asserts at engine or message boundaries
- [ ] Includes a case that fails for a stub implementation