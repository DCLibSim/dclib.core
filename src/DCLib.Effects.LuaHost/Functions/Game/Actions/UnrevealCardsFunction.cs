namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.UnrevealCards(cards)</c>: ends the reveal of the cards, a CardGroup (or a single card), without moving them. They are part of their
/// zone's contents again. Returns how many cards stopped being revealed.
/// </summary>
internal sealed class UnrevealCardsFunction : ILuaFunction<UnrevealCardsFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
    private readonly IGameStateService gameStateService;

    public record Request(IReadOnlyList<GameCardId> Cards);

    public UnrevealCardsFunction(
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

    public LuaValue Handle(Request request) => intConverter.ConvertToScript(gameStateService.UnrevealCards(request.Cards));
}
