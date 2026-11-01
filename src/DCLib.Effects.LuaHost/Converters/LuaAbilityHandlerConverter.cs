namespace DCLib.Effects.LuaHost.Converters;

using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using Exceptions;
using NuLua;

internal sealed class LuaAbilityHandlerConverter : IConverter<AbilityHandler>
{
    private const string CardSuffix = "-card";
    private const string CharacterSuffix = "-character";
    
    private readonly IConverter<GameCardId> cardConverter;
    private readonly IConverter<GameCharacterId> characterConverter;
    private readonly IConverter<int> intConverter;

    public LuaAbilityHandlerConverter(IConverter<GameCardId> cardConverter, IConverter<GameCharacterId> characterConverter, IConverter<int> intConverter)
    {
        this.cardConverter = cardConverter;
        this.characterConverter = characterConverter;
        this.intConverter = intConverter;
    }
    
    public AbilityHandler ConvertToTarget(LuaValue source)
    {
        if (source.Type is LuaValueType.Number)
        {
            // The only time a handler might be a number would be if it's a player.
            return (Player) intConverter.ConvertToTarget(source);
        }

        if (source.Type is not LuaValueType.UserData)
        {
            // The only other valid type for a handler is a string.
            throw new InvalidLuaDataTypeException<AbilityHandler>(source);
        }
        
        var id = source.Read<LuaId>();
        return id.Kind switch
        {
            LuaIdKind.Card => new GameCardId(id.Value),
            LuaIdKind.Character => new GameCharacterId(id.Value),
            // Abilities are IDs too, but they are not valid handlers.
            LuaIdKind.Ability or _ => throw new InvalidLuaDataTypeException<AbilityHandler>(source),
        };
    }

    public LuaValue ConvertToSource(AbilityHandler target)
    {
        return target.Match<LuaValue>(
            cardConverter.ConvertToSource,
            characterConverter.ConvertToSource,
            player => intConverter.ConvertToSource((int) player));
    }
}