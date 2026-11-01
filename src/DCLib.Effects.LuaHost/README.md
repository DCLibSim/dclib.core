# DCLib.Effects.LuaHost

A Lua interpreter and registration layer for card scripts. It runs each card's Lua script and turns what the script defines into the C# delegates and abilities the rules engine already uses.

## How it works

1. **Load.** `DcLibScriptRuntime.InitialiseAsync` creates one Lua state and runs a shared initialisation script, then every card script.
2. **Define.** A card script starts with `local s, id = GetId()`, which returns the card's own table. The script defines `function s.initial_function(card)` and any helper functions as fields on `s`, in any order. Nothing is registered at load time.
3. **Register.** `RegisterCardAbilitiesAsync(cardId, cardNumber)` calls `s.initial_function(card)` for one physical card. It calls `Ability.Register({ ... })`, which creates the ability through `IAbilityService`. A card with no script is skipped and the call returns `false`. A script with no `initial_function` also returns `false` and logs a warning naming the card.
4. **Convert.** Lua functions in an ability (`value`, `target`) are wrapped as the engine's `ValueFunc` and `TargetFunc` delegates. When the engine calls one, it calls back into Lua.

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
        value    = s.bonus,
    })
end

-- Helpers live on `s`, so they can sit below the entry point.
s.bonus = 1000
```

## What Lua can call

| Lua | Purpose |
|---|---|
| `GetId()` | Returns the card's own table `s` and its id |
| `Ability.Register({...})` | Register an ability; returns its id |
| `character:IsColour(colour)`, `character:IsLevel(level)` | Query a character |

Cards, characters and abilities appear in Lua as ID objects. Methods are called on them with `:` (for example `target:IsColour(COLOUR_RED)`).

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