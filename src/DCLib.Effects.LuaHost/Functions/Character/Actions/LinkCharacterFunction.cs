namespace DCLib.Effects.LuaHost.Functions.Character.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>character:LinkCharacter(other)</c>: links another character to the character. The other character leaves the field with its digivolution
/// and link cards trashed. Returns true if it was linked. As with <c>Link</c>, the cost and the Linked event belong to the Procedure.
/// </summary>
internal sealed class LinkCharacterFunction : IAsyncLuaFunction<LinkCharacterFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request(
        [LuaFuncArgument(0)] GameCharacterId CharacterId,
        [LuaFuncArgument(1)] GameCharacterId OtherCharacterId);

    public LinkCharacterFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
        await characterService.LinkCharacterToCharacter(request.CharacterId, request.OtherCharacterId, cancellationToken);
}
