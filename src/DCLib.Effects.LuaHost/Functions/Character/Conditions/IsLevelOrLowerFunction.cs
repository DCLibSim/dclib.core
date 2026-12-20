namespace DCLib.Effects.LuaHost.Functions.Character.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>character:IsLevelOrLower(level)</c>: whether the character's level is the level or lower. A character with no level (a Tamer, for
/// example) is false.
/// </summary>
internal sealed class IsLevelOrLowerFunction : ILuaFunction<IsLevelOrLowerFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request(
        [LuaFuncArgument(0)] GameCharacterId CharacterId,
        [LuaFuncArgument(1)] int Level);

    public IsLevelOrLowerFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        characterService.GetLevel(request.CharacterId) is { } level && level <= request.Level;
}
