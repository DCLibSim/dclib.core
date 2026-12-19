namespace DCLib.Effects.LuaHost.Functions.Character.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>character:GetLinks()</c>: a CardGroup of the cards linked to the character.
/// </summary>
internal sealed class GetLinkedCardsFunction : ILuaFunction<GetLinkedCardsFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
    private readonly ICharacterService characterService;

    public record Request([LuaFuncArgument(0)] GameCharacterId CharacterId);

    public GetLinkedCardsFunction(ILuaFuncArgumentsReader argumentsReader, ILuaConverter<IReadOnlyList<GameCardId>> groupConverter, ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.groupConverter = groupConverter;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => groupConverter.ConvertToScript(characterService.GetLinkedCards(request.CharacterId));
}
