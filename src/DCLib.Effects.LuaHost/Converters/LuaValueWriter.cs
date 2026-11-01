namespace DCLib.Effects.LuaHost.Converters;

using DCLib.Core.Rules.Abstractions.Models;
using NuLua;

/// <summary>
/// Converts supported DCLib values to Lua values.
/// </summary>
internal sealed class LuaValueWriter
{
    public LuaValue ToLuaValue<TValue>(TValue value) =>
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
}
