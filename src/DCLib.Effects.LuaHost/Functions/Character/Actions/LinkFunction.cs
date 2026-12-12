namespace DCLib.Effects.LuaHost.Functions.Character.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>character:Link(card)</c>: links the card to the character. Returns true if it was linked, false if the engine refused the move.
/// It only moves the card: the memory cost is paid by the Procedure that runs it, and the Linked trigger event is raised by the engine once
/// that Procedure's operation succeeds.
/// </summary>
internal sealed class LinkFunction : ILuaFunction<LinkFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request(
        [LuaFuncArgument(0)] GameCharacterId CharacterId,
        [LuaFuncArgument(1)] GameCardId CardId);

    public LinkFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        characterService.AddAsLinkedCard(request.CharacterId, request.CardId);
}
