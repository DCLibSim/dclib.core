namespace DCLib.Effects.LuaHost.Functions.Character.Conditions;

using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>character:IsColour(colours)</c>: whether the character has AT LEAST ONE of the colours in the mask, so <c>COLOUR_RED | COLOUR_YELLOW</c> is
/// "red or yellow". A single colour is the usual case. An empty mask (0) is false.
/// </summary>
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
        (characterService.GetColour(request.CharacterId) & request.Colour) != 0;
}
