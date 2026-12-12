namespace DCLib.Effects.LuaHost.Functions.Game;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

internal static class GameFunctionHelpers
{
    // LuaFuncArguments throws past its length, so a missing trailing argument reads as nil.
    public static LuaValue Arg(LuaFuncArguments args, int index) => index < args.Length ? args[index] : LuaValue.Nil;

    // Lua truthiness: only nil and false are false.
    public static bool IsTruthy(LuaValue value) =>
        value.Type is not LuaValueType.Nil && (value.Type is not LuaValueType.Boolean || value.Read<bool>());

    // Everything from start on, which scripts pass through to their filter function.
    public static LuaValue[] ExtraArguments(LuaFuncArguments args, int start)
    {
        var extras = new LuaValue[Math.Max(0, args.Length - start)];
        for (var index = 0; index < extras.Length; index++)
        {
            extras[index] = args[start + index];
        }

        return extras;
    }

    // Wraps a Lua filter as an engine filter, using Lua truthiness (only nil and false are false).
    public static Func<TId, bool> CreateFilter<TId>(LuaFunction? filter, LuaValue[] extras, ILuaConverter<TId> idConverter)
    {
        if (filter is null)
        {
            return _ => true;
        }

        return item =>
        {
            var arguments = new LuaValue[extras.Length + 1];
            arguments[0] = idConverter.ConvertToScript(item);
            Array.Copy(extras, 0, arguments, 1, extras.Length);
            var result = filter.Invoke(arguments);
            return result.Length > 0 && result[0].Type is not LuaValueType.Nil
                && (result[0].Type is not LuaValueType.Boolean || result[0].Read<bool>());
        };
    }

    // A single card (userdata) or a CardGroup.
    public static IReadOnlyList<GameCardId> ReadCards(LuaValue cards, ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<IReadOnlyList<GameCardId>> groupConverter) =>
        cards.Type is LuaValueType.UserData ? [cardConverter.ConvertToEngine(cards)] : groupConverter.ConvertToEngine(cards);
}
