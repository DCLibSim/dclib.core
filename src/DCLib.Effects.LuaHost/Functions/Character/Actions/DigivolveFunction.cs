namespace DCLib.Effects.LuaHost.Functions.Character.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using NuLua;

/// <summary>
/// <c>character:Digivolve(card)</c>: places the card on top of the character, which pushes the old top card down into its digivolution cards.
/// Returns true if the card was added, false if the engine refused the move. It only moves the cards: the memory cost is paid by the Procedure
/// that runs it, and the Digivolved trigger event is raised by the engine once that Procedure's operation succeeds.
/// </summary>
internal sealed class DigivolveFunction : ILuaFunction<DigivolveFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ICharacterService characterService;

    public record Request(
        [LuaFuncArgument(0)] GameCharacterId CharacterId,
        [LuaFuncArgument(1)] GameCardId CardId);

    public DigivolveFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
    {
        this.argumentsReader = argumentsReader;
        this.characterService = characterService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public LuaValue Handle(Request request) =>
        characterService.AddAsTopCard(request.CharacterId, request.CardId);
}
