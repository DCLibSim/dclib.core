namespace DCLib.Effects.LuaHost.Functions.Character.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>character:GetMaximumLinks()</c>: how many cards can be linked to the character.
/// </summary>
internal sealed class GetMaximumLinksFunction : ILuaFunction<GetMaximumLinksFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<int> intConverter;
    private readonly ICharacterService characterService;

    public record Request([LuaFuncArgument(0)] GameCharacterId CharacterId);

    public GetMaximumLinksFunction(ILuaFuncArgumentsReader argumentsReader, ILuaConverter<int> intConverter, ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.intConverter = intConverter;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => intConverter.ConvertToScript(characterService.GetMaximumLinks(request.CharacterId));
}
