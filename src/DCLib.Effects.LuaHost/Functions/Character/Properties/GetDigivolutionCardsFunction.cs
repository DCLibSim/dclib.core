namespace DCLib.Effects.LuaHost.Functions.Character.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

internal sealed class GetDigivolutionCardsFunction : ILuaFunction<GetDigivolutionCardsFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;

    public record Request(
        [LuaFuncArgument(0)] GameCharacterId CharacterId);

    public GetDigivolutionCardsFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ICharacterService characterService,
        ILuaConverter<IReadOnlyList<GameCardId>> groupConverter)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
        this.groupConverter = groupConverter;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        groupConverter.ConvertToScript(characterService.GetDigivolutionCards(request.CharacterId));
}
