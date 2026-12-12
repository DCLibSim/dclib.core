namespace DCLib.Effects.LuaHost.Functions.Character.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>character:CanDeclareAttack()</c>: whether the character can declare an attack at all, whatever the target.</summary>
internal sealed class CanDeclareAttackFunction : ILuaFunction<CanDeclareAttackFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request([LuaFuncArgument(0)] GameCharacterId CharacterId);

    public CanDeclareAttackFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => characterService.CanDeclareAttack(request.CharacterId);
}
