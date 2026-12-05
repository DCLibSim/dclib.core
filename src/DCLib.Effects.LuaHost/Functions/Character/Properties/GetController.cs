namespace DCLib.Effects.LuaHost.Functions.Character.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

internal sealed class GetController : ILuaFunction<GetController.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request(
        [LuaFuncArgument(0)] GameCharacterId CharacterId);

    public GetController(
        ILuaFuncArgumentsReader argumentsReader,
        ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args)
    {
        return argumentsReader.Read<Request>(args);
    }

    public LuaValue Handle(Request request)
    {
        var result = characterService.GetController(request.CharacterId);
        return LuaValue.FromNumber((int)result);
    }
}
