namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using System.Runtime.CompilerServices;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaValueFuncConverter(
    ILuaConverter<AbilityId> abilityIdLuaConverter,
    ILuaConverter<GameCardId> cardIdLuaConverter,
    ILuaConverter<GameCharacterId> characterIdLuaConverter,
    ILuaConverter<int> intLuaConverter) : ILuaConverter<ValueFunc>
{
    private sealed record LuaOrigin(LuaValue Value);

    // Remembers the Lua value a ValueFunc came from, so a round trip returns the
    // original instead of wrapping a wrapper. Instance-level on purpose: a LuaValue
    // belongs to one Lua state, so this converter must be one-per-state.
    private readonly ConditionalWeakTable<ValueFunc, LuaOrigin> origins = new();

    public ValueFunc ConvertToEngine(LuaValue source)
    {
        ValueFunc result;

        switch (source.Type)
        {
            case LuaValueType.Number:
                var constant = intLuaConverter.ConvertToEngine(source); // read once
                result = (_, _, _, _, _, _) => constant;
                break;

            case LuaValueType.Function:
                var rawFunc = source.Read<LuaFunction>();
                result = (self, card, character, player, ability, reason) =>
                {
                    var returned = rawFunc.Invoke(
                        abilityIdLuaConverter.ConvertToScript(self),
                        Optional(card, cardIdLuaConverter),
                        Optional(character, characterIdLuaConverter),
                        OptionalPlayer(player),
                        Optional(ability, abilityIdLuaConverter),
                        ConvertReasonToScript(reason));

                    return intLuaConverter.ConvertToEngine(returned[0]);
                };
                break;

            default:
                throw new InvalidLuaDataTypeException<ValueFunc>(source);
        }

        origins.Add(result, new LuaOrigin(source));
        return result;
    }

    public LuaValue ConvertToScript(ValueFunc target)
    {
        // Came from Lua originally: hand back the same Lua value.
        if (origins.TryGetValue(target, out var origin))
        {
            return origin.Value;
        }

        // Native C# ValueFunc: expose it as a Lua function with the same
        // positional signature, function(self, card, character, player, ability, reason).
        return CreateLuaFunction(args =>
        {
            var self = abilityIdLuaConverter.ConvertToEngine(Arg(args, 0));
            var card = ReadOptional(args, 1, cardIdLuaConverter);
            var character = ReadOptional(args, 2, characterIdLuaConverter);
            var player = ReadOptionalPlayer(args, 3);
            var ability = ReadOptional(args, 4, abilityIdLuaConverter);
            var reason = ConvertReasonToEngine(Arg(args, 5));

            return intLuaConverter.ConvertToScript(target(self, card, character, player, ability, reason));
        });
    }

    // Nullable structs (GameCardId?, Player?, ...) -> value or Lua nil.
    private static LuaValue Optional<T>(T? value, ILuaConverter<T> luaConverter) where T : struct =>
        value is { } v ? luaConverter.ConvertToScript(v) : LuaValue.Nil;

    private LuaValue OptionalPlayer(Player? player) =>
        player is { } value ? intLuaConverter.ConvertToScript((int)value) : LuaValue.Nil;

    private Player? ReadOptionalPlayer(IReadOnlyList<LuaValue> args, int index)
    {
        var value = Arg(args, index);
        return value.Type is LuaValueType.Nil
            ? null
            : new Player(checked((byte)intLuaConverter.ConvertToEngine(value)));
    }

    private LuaValue ConvertReasonToScript(Reason reason) =>
        intLuaConverter.ConvertToScript(checked((int)(ulong)reason));

    private Reason ConvertReasonToEngine(LuaValue value) =>
        (Reason)(ulong)intLuaConverter.ConvertToEngine(value);

    // Lua nil or a missing trailing argument -> null.
    private static T? ReadOptional<T>(IReadOnlyList<LuaValue> args, int index, ILuaConverter<T> luaConverter)
        where T : struct
    {
        var arg = Arg(args, index);
        return arg.Type is LuaValueType.Nil ? null : luaConverter.ConvertToEngine(arg);
    }

    private static LuaValue Arg(IReadOnlyList<LuaValue> args, int index) =>
        index < args.Count ? args[index] : LuaValue.Nil;

    // The only NuLua-specific line: wrap a C# callback as a Lua function value.
    private static LuaValue CreateLuaFunction(Func<IReadOnlyList<LuaValue>, LuaValue> callback) =>
        throw new NotImplementedException("Replace with NuLua's CLR-function-to-LuaValue API.");
}