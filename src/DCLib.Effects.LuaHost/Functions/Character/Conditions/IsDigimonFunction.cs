namespace DCLib.Effects.LuaHost.Functions.Character.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary><c>character:IsDigimon()</c>: whether the character is a Digimon, as <see cref="ICharacterService.IsDigimon"/> says. A Tamer is not.</summary>
internal sealed class IsDigimonFunction : ILuaFunction<IsDigimonFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request([LuaFuncArgument(0)] GameCharacterId CharacterId);

    public IsDigimonFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) => characterService.IsDigimon(request.CharacterId);
}
