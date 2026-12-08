namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.PlayCards(cards, player, location, cost)</c>: <c>player</c> plays the cards, a CardGroup (or a single card), onto the field, from wherever they are.
/// <c>location</c> is optional (nil is <c>LOCATION_BATTLE_AREA</c>). <c>cost</c> is optional: nil pays each card's play cost, a number pays that much instead,
/// so <c>0</c> plays the cards without paying their cost. Interrupts such as DigiXros open as in any play, and [On Play] abilities trigger.
/// Returns how many cards were played.
/// </summary>
internal sealed class PlayCardsFunction : IAsyncLuaFunction<PlayCardsFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
    private readonly IGameStateService gameStateService;

    public record Request(IReadOnlyList<GameCardId> Cards, int Player, Location? Location = null, int? Cost = null);

    public PlayCardsFunction(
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
        var location = GameFunctionHelpers.Arg(args, 2);
        var cost = GameFunctionHelpers.Arg(args, 3);
        return new Request(
            GameFunctionHelpers.ReadCards(GameFunctionHelpers.Arg(args, 0), cardConverter, groupConverter),
            intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 1)),
            location.Type is LuaValueType.Nil ? null : (Location) intConverter.ConvertToEngine(location),
            cost.Type is LuaValueType.Nil ? null : intConverter.ConvertToEngine(cost));
    }

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var numberOfPlayedCards = await gameStateService.PlayCards(request.Cards, (Player) request.Player, request.Location, request.Cost, cancellationToken);
        return intConverter.ConvertToScript(numberOfPlayedCards);
    }
}
