namespace DCLib.Effects.LuaHost.Functions.Character.Conditions;

using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

internal sealed class IsColourFunction : ILuaFunction<IsColourFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request(
        [LuaFuncArgument(0)] GameCharacterId CharacterId,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Colour Colour);

    public IsColourFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        (characterService.GetColour(request.CharacterId) & request.Colour) == request.Colour;
}
