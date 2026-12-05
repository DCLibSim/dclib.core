namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.CreateCharacter(card, player, location)</c>: creates a new character from the card on <c>player</c>'s field in <c>location</c>
/// (such as LOCATION_BATTLE_AREA), and returns it, or nil if it could not be created. It is only the creation: it does not raise the play
/// trigger, which is what makes it suitable for DNA Digivolution. The new character is Unsuspended.
/// </summary>
internal sealed class CreateCharacterFunction : ILuaFunction<CreateCharacterFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ICharacterService characterService;

    public record Request(
        [LuaFuncArgument(0)] GameCardId CardId,
        [LuaFuncArgument(1)] int Player,
        [LuaFuncArgument(2)] int Location);

    public CreateCharacterFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<GameCharacterId> characterConverter,
        ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterConverter = characterConverter;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request)
    {
        var created = characterService.CreateCharacter(request.CardId, (Player) request.Player, (Location) request.Location);
        return created is { } id ? characterConverter.ConvertToScript(id) : LuaValue.Nil;
    }
}
