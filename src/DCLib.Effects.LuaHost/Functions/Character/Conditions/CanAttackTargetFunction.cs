namespace DCLib.Effects.LuaHost.Functions.Character.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>character:CanAttackTarget(target)</c>: whether the character can declare an attack on <c>target</c>.</summary>
internal sealed class CanAttackTargetFunction : ILuaFunction<CanAttackTargetFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request([LuaFuncArgument(0)] GameCharacterId CharacterId, [LuaFuncArgument(1)] GameCharacterId TargetId);

    public CanAttackTargetFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => characterService.CanAttackTarget(request.CharacterId, request.TargetId);
}
