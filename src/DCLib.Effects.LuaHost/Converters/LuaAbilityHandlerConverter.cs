namespace DCLib.Effects.LuaHost.Converters;

using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaAbilityHandlerConverter : IConverter<LuaValue, AbilityHandler>
{
    public AbilityHandler ConvertToTarget(LuaValue value, LuaConversionContext context)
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

        var playerNumber = player.Type == LuaValueType.Number
            ? (int)player.Read<double>()
            : (int?)null;

        return playerNumber switch
        {
            0 => new Player(0),
            1 => new Player(1),
            _ => throw new ArgumentException("A player ability handler must be 0 or 1."),
        };
    }

    public LuaValue ConvertToSource(AbilityHandler handler, LuaConversionContext context)
    {
        var table = context.State.CreateTable();
        handler.Match(
            card =>
            {
                table["card"] = card.ToString();
                return true;
            },
            character =>
            {
                table["character"] = character.ToString();
                return true;
            },
            player =>
            {
                table["player"] = (bool)player ? 1 : 0;
                return true;
            });

        return table;
    }
}
