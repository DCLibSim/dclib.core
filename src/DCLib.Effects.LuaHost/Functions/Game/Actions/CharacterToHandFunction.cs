namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.CharacterToHand(group, reason)</c>: returns the characters in a CharacterGroup to the hand, including any interrupt windows,
/// and returns how many were returned.
/// </summary>
internal sealed class CharacterToHandFunction : IAsyncLuaFunction<CharacterToHandFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<int> intConverter;
    private readonly IGameStateService gameStateService;

    public record Request(
        [LuaFuncArgument(0)] IReadOnlyList<GameCharacterId> Characters,
        [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Reason Reason);

    public CharacterToHandFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<int> intConverter,
        IGameStateService gameStateService)
    {
        this.argumentsReader = argumentsReader;
        this.intConverter = intConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
        intConverter.ConvertToScript(
            await gameStateService.CharactersToHand(request.Characters, request.Reason, cancellationToken));
}
