# DCLib.Effects.LuaHost

A Lua interpreter and registration layer for card scripts. It runs each card's Lua script and turns what the script defines into the C# delegates and abilities the rules engine already uses.

## How it works

1. **Load.** `DcLibScriptRuntime.InitialiseAsync` creates one Lua state and runs a shared initialisation script, then every card script.
2. **Define.** A card script starts with `local s, id = GetId()`: `s` is a fresh table associated with the set number in `id`. Define `s.initial_function(card)` and any helpers as fields on `s`; helpers can be declared after the entry point because it runs only after the script has loaded.
3. **Register.** After the script loads, the runtime associates `s.initial_function` with the set number. `RegisterCardAbilitiesAsync(cardId, cardNumber)` invokes that function for one physical card. It calls `Ability.Register({ ... })`, which creates the ability through `IAbilityService`. A card with no script or no `initial_function` is skipped and the call returns `false`.
4. **Convert.** Lua functions in an ability (`value`, `target`, `activation`, `condition`, and `operation`) are wrapped as engine delegates. Lua operations run synchronously, then return their result through the engine's awaitable operation contract.

```lua
local s, id = GetId()

function s.initial_function(card)
    Ability.Register({
        source   = card,
        handler  = card,
        type     = ABILITY_TYPE_CONTINUOUS,
        modifier = ABILITY_MODIFIER_INHERITED,
        location = LOCATION_BATTLE_AREA,
        effect   = EFFECT_UPDATE_DP,
        value    = 1000,
        operation = function(self, player, targetCards, targetCharacters, targetPlayer, reasonAbility, reasonPlayer)
            -- Run the ability's operation.
        end,
    })
end

-- Helpers live on s, so they can be declared after the entry point.
s.bonus = 1000
```

## What Lua can call

| Lua | Purpose |
|---|---|
| `GetId()` | Returns the card's own helper table `s` and set number `id` |
| `Ability.Register({...})` | Register an ability; returns its id |
| `Game.LoadScript(name)` | Run another Lua script, read through the host's `ILuaScriptSource`. Each name runs once; returns false if it was already loaded |
| `Game.CreateCharacter(card, player, location)` | Create a new character from a card on the player's field, without the play trigger. Returns the character, or nil |
| `Game.PerformProcedure({ ability, handler, cards, characters, operation, trigger, reason, pay_cost })` | Perform a Procedure from the parameters given (for an effect that performs a Procedure differently from the one its card registers). The reason ability, the player and the cost (the `value` of `ability`) come from `ability`; `pay_cost` (default true) says whether to pay it. `cards` and `characters` (nil, an id or a group) are the operation's targets. The engine runs `operation`, and raises `trigger` with `reason` once it succeeds. Returns true if it succeeded |
| `character:IsColour(colour)`, `character:IsLevel(level)`, `character:IsName(cardName)` | Query a character |

Cards, characters and abilities appear in Lua as ID objects. Methods are called on them with `:` (for example `target:IsColour(COLOUR_RED)`).

## Loading other scripts

`Initialise.lua` runs first and can call `Game.LoadScript("Utility.lua")` for the scripts it needs, and any loaded script can load more. The host
implements `ILuaScriptSource` (an async `ReadAsync(name)`) and registers it next to `AddDcLibLuaHost`; it decides where a name is found
(by convention, beside `Initialise.lua`). Names are relative with forward slashes: rooted paths, `..` and backslashes are rejected. A missing
script throws `LuaScriptNotFoundException`. Scripts run through NuLua's async API, so `Game.LoadScript` can be called from a script body or an
`operation`, but not from `value`, `target` or `condition`, which the engine calls synchronously.

## Layout

| Folder | Contents |
|---|---|
| `DcLibScriptRuntime.cs` | Entry point: load scripts, register a card's abilities |
| `Builder/` | Builds the Lua state: tables, functions and scripts, in order |
| `Card/`, `Ability/`, `Character/` | The Lua functions exposed to scripts |
| `Converters/` | Convert between Lua values and engine types, and read function arguments |

## Adding a Lua function

1. Write a class implementing `ILuaFunction<TRequest>`: a request record decoded from the Lua arguments, and a `Handle` method that calls an engine service.
2. Add it to the table in the matching `Register...Table` method.
3. Register the class in that folder's `ServiceCollectionExtensions`.

## Tests

`DCLib.Effects.LuaHost.UnitTests` loads real `.lua` scripts (ST1-03 Agumon) and drives them through `PuzzleHandler`.