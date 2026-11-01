namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Exceptions;
using LuaUserData;
using NuLua;

internal sealed class LuaAbilityHandlerConverter : ILuaConverter<AbilityHandler>
{
    private const string CardSuffix = "-card";
    private const string CharacterSuffix = "-character";
    
    private readonly ILuaConverter<GameCardId> cardLuaConverter;
    private readonly ILuaConverter<GameCharacterId> characterLuaConverter;
    private readonly ILuaConverter<int> intLuaConverter;

    public LuaAbilityHandlerConverter(ILuaConverter<GameCardId> cardLuaConverter, ILuaConverter<GameCharacterId> characterLuaConverter, ILuaConverter<int> intLuaConverter)
    {
        this.cardLuaConverter = cardLuaConverter;
        this.characterLuaConverter = characterLuaConverter;
        this.intLuaConverter = intLuaConverter;
    }
    
    public AbilityHandler ConvertToEngine(LuaValue source)
    {
        if (source.Type is LuaValueType.Number)
        {
            // The only time a handler might be a number would be if it's a player.
            return (Player) intLuaConverter.ConvertToEngine(source);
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

    public LuaValue ConvertToScript(AbilityHandler target)
    {
        return target.Match<LuaValue>(
            cardLuaConverter.ConvertToScript,
            characterLuaConverter.ConvertToScript,
            player => intLuaConverter.ConvertToScript((int) player));
    }
}