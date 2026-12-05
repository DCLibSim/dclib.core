namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.SelectCards(player, cards, min, max)</c>: asks <c>player</c> to choose between <c>min</c> and <c>max</c> of the cards in a CardGroup
/// that is already in hand, and returns the chosen ones as a CardGroup. When exactly as many cards as <c>min</c> can be chosen, they are all
/// returned without asking. The cards may be in the player's hand or in the battle area, which includes the cards under a character.
/// </summary>
internal sealed class SelectCardsFunction : IAsyncLuaFunction<SelectCardsFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
    private readonly IGameStateService gameStateService;

    public record Request(int Player, IReadOnlyList<GameCardId> Cards, int Min, int Max);

    public SelectCardsFunction(
        ILuaConverter<int> intConverter,
        ILuaConverter<IReadOnlyList<GameCardId>> groupConverter,
        IGameStateService gameStateService)
    {
        this.intConverter = intConverter;
        this.groupConverter = groupConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => new(
        intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 0)),
        groupConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 1)),
        intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 2)),
        intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 3)));

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        // Offer only the group's cards, by filtering on membership, because the engine selects by location and filter rather than from a list.
        var selected = await gameStateService.SelectTargetCard(
            (Player) request.Player,
            request.Cards.Contains,
            Location.Hand | Location.BattleArea,
            Location.Unknown,
            request.Min,
            request.Max,
            [],
            cancellationToken);
        return groupConverter.ConvertToScript(selected);
    }
}
