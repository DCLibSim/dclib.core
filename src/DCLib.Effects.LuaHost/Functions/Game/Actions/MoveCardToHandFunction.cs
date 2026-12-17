namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.MoveCardToHand(cards, reason)</c>: moves the cards, a CardGroup (or a single card), to the hand, including any interrupt
/// windows, and returns how many were moved.
/// </summary>
internal sealed class MoveCardToHandFunction : IAsyncLuaFunction<MoveCardToHandFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
    private readonly IGameStateService gameStateService;

    public record Request(IReadOnlyList<GameCardId> Cards, Reason Reason);

    public MoveCardToHandFunction(
        ILuaConverter<int> intConverter,
        ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<IReadOnlyList<GameCardId>> groupConverter,
        IGameStateService gameStateService)
    {
        this.intConverter = intConverter;
        this.cardConverter = cardConverter;
        this.groupConverter = groupConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args)
    {
        var cards = GameFunctionHelpers.Arg(args, 0);
        return new Request(
            cards.Type is LuaValueType.UserData ? [cardConverter.ConvertToEngine(cards)] : groupConverter.ConvertToEngine(cards),
            (Reason) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 1)));
    }

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
        intConverter.ConvertToScript(
            await gameStateService.MoveCardsToHand(request.Cards, request.Reason, cancellationToken));
}
