namespace DCLib.Effects.LuaHost.Functions.Character.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

internal sealed class GetTopCardFunction : ILuaFunction<GetTopCardFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;
    private readonly ILuaConverter<GameCardId> cardConverter;

    public record Request(
        [LuaFuncArgument(0)] GameCharacterId CharacterId);

    public GetTopCardFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ICharacterService characterService,
        ILuaConverter<GameCardId> cardConverter)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
        this.cardConverter = cardConverter;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        cardConverter.ConvertToScript(characterService.GetTopCard(request.CharacterId));
}
