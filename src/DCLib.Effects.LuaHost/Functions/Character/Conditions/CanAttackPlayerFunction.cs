namespace DCLib.Effects.LuaHost.Functions.Character.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>character:CanAttackPlayer()</c>: whether the character can declare an attack on the opposing player.</summary>
internal sealed class CanAttackPlayerFunction : ILuaFunction<CanAttackPlayerFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request([LuaFuncArgument(0)] GameCharacterId CharacterId);

    public CanAttackPlayerFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => characterService.CanAttackPlayer(request.CharacterId);
}
