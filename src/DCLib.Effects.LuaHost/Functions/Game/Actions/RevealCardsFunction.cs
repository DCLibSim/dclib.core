namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.RevealCards(cards)</c>: reveals the cards, a CardGroup (or a single card), where they are. A revealed card has not moved, but it is
/// not part of its zone's contents (it is not counted and cannot be targeted) until <c>Game.UnrevealCards</c> or until it moves.
/// Any card can be revealed, in any zone. Returns how many cards were newly revealed.
/// </summary>
internal sealed class RevealCardsFunction : ILuaFunction<RevealCardsFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
    private readonly IGameStateService gameStateService;

    public record Request(IReadOnlyList<GameCardId> Cards);

    public RevealCardsFunction(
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

    public Request Decode(LuaFuncArguments args) => new(GameFunctionHelpers.ReadCards(GameFunctionHelpers.Arg(args, 0), cardConverter, groupConverter));

    public LuaValue Handle(Request request) => intConverter.ConvertToScript(gameStateService.RevealCards(request.Cards));
}
