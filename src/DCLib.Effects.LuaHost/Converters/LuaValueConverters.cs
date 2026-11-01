namespace DCLib.Effects.LuaHost.Converters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

/// <summary>
/// Converts between Lua values and typed DCLib values.
/// </summary>
internal static class LuaValueConverters
{
    public static LuaValue ToLuaValue<TValue>(TValue value) =>
        value switch
        {
            null => LuaValue.Nil,
            LuaValue luaValue => luaValue,
            AbilityId abilityId => abilityId.ToString(),
            GameCardId cardId => cardId.ToString(),
            GameCharacterId characterId => characterId.ToString(),
            string text => text,
            bool boolean => boolean,
            int number => number,
            long number => number,
            double number => number,
            _ => throw new NotSupportedException($"Cannot convert {typeof(TValue)} to a Lua value."),
        };

    public static AbilityId ReadAbilityId(LuaValue value)
    {
        return value.Type != LuaValueType.String
            ? throw new InvalidLuaDataTypeException<AbilityId>(value)
            : new AbilityId(Guid.Parse(value.Read<string>()));
    }

    public static AbilityHandler ReadAbilityHandler(LuaValue value)
    {
        if (value.Type == LuaValueType.Nil)
        {
            throw new InvalidLuaDataTypeException<AbilityHandler>(value);
        }

        if (value.Type != LuaValueType.Table)
        {
            return new GameCardId(Guid.Parse(value.Read<string>()));
        }

        var handler = value.Read<LuaTable>();
        var card = handler["card"];
        var character = handler["character"];
        var player = handler["player"];
        var typeCount = (card.Type != LuaValueType.Nil ? 1 : 0)
                        + (character.Type != LuaValueType.Nil ? 1 : 0)
                        + (player.Type != LuaValueType.Nil ? 1 : 0);

        if (typeCount != 1)
        {
            throw new ArgumentException("A typed ability handler must specify exactly one of 'card', 'character', or 'player'.");
        }

        if (card.Type != LuaValueType.Nil)
        {
            return new GameCardId(Guid.Parse(card.Read<string>()));
        }

        if (character.Type != LuaValueType.Nil)
        {
            return new GameCharacterId(Guid.Parse(character.Read<string>()));
        }

        return ReadInt(player) switch
        {
            0 => new Player(0),
            1 => new Player(1),
            _ => throw new ArgumentException("A player ability handler must be 0 or 1."),
        };
    }

    // VERIFY: LuaValueType.Number and Read<double>() on a Lua 5.3 integer. Lua 5.3 has an integer subtype, so an
    // integer such as `1` may need Read<long>() instead.
    public static int? ReadInt(LuaValue value) =>
        value.Type == LuaValueType.Number ? (int)value.Read<double>() : null;
}
