namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.DrawCards(player, count)</c>: <c>player</c> draws <c>count</c> cards from the top of their deck.
/// Returns how many were drawn, which is fewer than <c>count</c> when the deck runs out.
/// </summary>
internal sealed class DrawCardsFunction : IAsyncLuaFunction<DrawCardsFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<int> intConverter;
    private readonly IGameStateService gameStateService;

    public record Request(
        [LuaFuncArgument(0)] int Player,
        [LuaFuncArgument(1)] int Count);

    public DrawCardsFunction(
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
            await gameStateService.DrawCards((Player) request.Player, request.Count, cancellationToken));
}
