---
name: create-lua-function
description: Use when exposing an engine capability to card scripts as a new Lua-callable function in DCLib.Effects.LuaHost (for example Character.IsColour or Ability.Register).
---

# Create a Lua function

A Lua function is a small class that decodes Lua arguments into a request record, calls one engine service, and returns a Lua value. The pattern is the same for every function in `Ability/`, `Card/` and `Character/`.

## Where things live
This is the only place the layout is written down. If files move, update this list and nothing else. If it is out of date, find the nearest existing function and mirror where it lives.

- **Function class**: in the Lua table's file (currently `<Table>/Lua<Table>.cs`)
- **Table registration**: the table's `Register<Table>Table` method, in that same file
- **DI registration**: the Lua table's service-collection extension (currently `<Table>/ServiceCollectionExtensions.cs`)
- **Runtime wiring** (new tables only): where the runtime registers tables (currently `DcLibScriptRuntime.InitialiseAsync`)
- **Test wiring** (new tables only): the test helper that builds the service provider (currently `LuaPuzzleMockCreator`)
- **Docs**: the Lua API table in the LuaHost README

## Before you start
1. Find the service you need in `DCLib.Core.Rules.Abstractions` (for example `ICharacterService`, `IAbilityService`). LuaHost references Abstractions only, never `DCLib.Core.Rules`.
2. Decide the Lua table the function belongs to (`Ability`, `Card`, `Character`, or a new one) and read the existing file for that table first, so the new function matches it.
3. Decide whether it is a **query** (read-only, synchronous, safe to call from a `target` or `value` function) or an **action**. Actions that can open an interrupt window must not be added as ordinary synchronous bindings. Ask the developer first.

## Steps
1. In the Lua table's file, add a `public sealed class <Name>Function : ILuaFunction<<Name>Function.Request>`.
2. Add a nested `public record Request(...)`:
    - Positional arguments: `[LuaFuncArgument(index)]` on every parameter.
    - Enums and flags arrive as integers: `[LuaFuncArgument(1, typeof(ILuaConverter<int>))] Colour Colour`.
    - Table arguments (like `Ability.Register`): `[LuaTableField("key")]`. Use `Required = false` for optional fields, and a nullable type for optional values so a missing field is not silently `0`.
    - The record must have exactly one public constructor.
3. Constructor injection order: `ILuaFuncArgumentsReader` first, then `ILuaConverter<T>` services, then Abstractions services.
4. `Decode(LuaFuncArguments args)` is `argumentsReader.Read<Request>(args)`. For a table argument, read `args[0]` as a `LuaTable`, throw `InvalidLuaDataTypeException<Request>` if it is not one, then call `argumentsReader.ReadTable<T>(table)`.
5. `Handle(Request)` calls the engine and returns a `LuaValue`. Return `LuaValue.Nil` when there is nothing to return. Return IDs through `ILuaConverter<GameCardId | GameCharacterId | AbilityId>.ConvertToScript`, never by constructing userdata yourself.
6. Register it in the table registration: `.CreateFunction<<Name>Function, <Name>Function.Request>("Name")`.
7. Register the class in DI as scoped (`services.AddScoped<...>()`). If you added a whole new table, also add it to the runtime wiring, before the ID metatables are initialised, and to the test wiring.
8. If the function takes an enum, tell the developer which constants scripts will need. Do not edit `Initialise.lua` yourself.

## ID methods
Cards, characters and abilities are userdata whose metatable `__index` is the global table of the same name. A function in `Character` is therefore callable as `Character.IsColour(id, c)` and as `id:IsColour(c)` with the id as argument 0. Static functions such as `Card.Define` and `Ability.Register` share that table, so do not give an instance method the same name as a static function.

## Rules
- Queries must be side-effect free and fast. They run inside delegates during effect evaluation.
- Never cache Lua values or `LuaFunction`s across games. One scope is one Lua state.
- Wrong argument types throw `InvalidLuaDataTypeException<T>`. Do not return `false` or `nil` to hide a bad call.

## Tests
Add a test in `DCLib.Effects.LuaHost.UnitTests` that runs a small Lua snippet through the real state (mirror an existing test such as `LuaIdMethodDispatchShould`) and asserts the engine effect or returned value. Include a failing-input case (wrong ID kind, wrong type). Ask the developer for the scenario to assert before writing it. Use short inline Lua snippets in the test. Do not create or edit card scripts or `Initialise.lua`; see `create-card-script-test`.

## Checklist
- [ ] Request record has one public constructor and an attribute on every parameter
- [ ] Only Abstractions services are used
- [ ] Registered in the table registration and in DI
- [ ] Test wiring registers it (new tables)
- [ ] Success and bad-input tests
- [ ] LuaHost README Lua API table updated