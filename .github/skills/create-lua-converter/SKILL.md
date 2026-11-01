---
name: create-lua-converter
description: Use when adding or changing a type converter between Lua values and engine types in DCLib.Effects.LuaHost, including ID types and Lua-function-to-delegate converters.
---

# Create a Lua type converter

A converter moves one engine type across the Lua boundary. `ILuaConverter<TEngine>` has two methods: `ConvertToEngine(LuaValue)` and `ConvertToScript(TEngine)`. The request reader finds converters by type in DI, so a converter must be registered to be usable in a request record.

## Where things live
This is the only place the layout is written down. If files move, update this list and nothing else. If it is out of date, find the nearest existing converter and mirror where it lives.

- **Converter classes**: currently `Converters/TypeConverters/`
- **ID converters and metatables**: currently `Converters/TypeConverters/LuaUserData/` (`LuaIdKind`, `LuaIdFactory`)
- **DI registration**: currently `AddLuaConverters` in `Converters/ServiceCollectionExtensions.cs`

## Before you start
1. Look at the nearest existing converter and copy its shape: `LuaIntConverter` (primitive), `LuaGameCardIdConverter` (ID), `LuaAbilityHandlerConverter` (union type), `LuaTargetFuncConverter` / `LuaValueFuncConverter` (Lua function to delegate).
2. Decide the Lua representation: number, string, userdata ID, or function.

## Steps
1. Add `internal sealed class Lua<Type>Converter : ILuaConverter<Type>` in the converter classes location.
2. `ConvertToEngine`: check `source.Type` first. On a wrong type throw `InvalidLuaDataTypeException<Type>(source)`. Do not coerce silently. For numeric enums validate the value (`Enum.IsDefined`, or a mask check for `[Flags]`).
3. `ConvertToScript`: return the Lua value, or throw `NotSupportedException` with a clear message if the direction is not needed.
4. Register it in DI with `TryAddScoped`. **Scoped, never singleton**: converters hold the `ILuaState` or `LuaValue`s, which belong to one state.
5. Nullable engine values (`GameCardId?`, `Player?`) are handled by the caller: Lua `nil` maps to `null`, otherwise the non-null converter is used. Reuse the `Optional` pattern in `LuaTargetFuncConverter`.

## ID types
An ID converter creates `LuaId(kind, guid)` userdata and checks `id.Kind` on the way in (a card id passed where a character is expected must throw). To add a new ID kind:
1. Add a `LuaIdKind` value.
2. Add a converter, and register it wrapped in `LuaIdConverterDecorator<T>` (this attaches the method table).
3. Add the kind and its global table name to `LuaIdFactory.IdTables`. That global table must be registered before `LuaIdFactory.Initialize` runs.

## Converting Lua functions to delegates
- Convert once, when the ability is registered. The returned delegate calls back into Lua on every evaluation.
- Pass arguments in the engine's delegate order, with `nil` for absent optionals.
- Handle missing return values and non-boolean `target` results deliberately (treat missing as `nil`; use Lua truthiness for booleans).
- These delegates run inside effect evaluation, so they must stay synchronous and must not open interrupt windows.
- Flags and `Reason` are 64-bit in the engine. Do not narrow them to `int` with a checked cast.

## Tests
- Round trip: engine value to Lua and back equals the original.
- Wrong Lua type and wrong ID kind both throw `InvalidLuaDataTypeException<T>`.
- `nil` handling for optional values.
- For delegate converters: a Lua function that returns nothing, and a function that errors.

## Checklist
- [ ] Registered with `TryAddScoped`
- [ ] Type check before every read
- [ ] No silent coercion or narrowing
- [ ] Round-trip and bad-input tests