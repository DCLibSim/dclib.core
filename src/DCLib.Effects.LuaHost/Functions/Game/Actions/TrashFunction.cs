namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

/// <summary>
/// <c>Game.Trash(cards, reason)</c>: trashes a card or a CardGroup. Returns how many cards were trashed.
/// </summary>
internal sealed class TrashFunction : ILuaFunction<TrashFunction.Request>
{
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
    private readonly ILuaConverter<int> intConverter;
    private readonly IGameStateService gameStateService;

    public record Request(IReadOnlyList<GameCardId> Cards, Reason Reason);

    public TrashFunction(ILuaConverter<GameCardId> cardConverter, ILuaConverter<IReadOnlyList<GameCardId>> groupConverter, ILuaConverter<int> intConverter, IGameStateService gameStateService)
    {
        this.cardConverter = cardConverter;
        this.groupConverter = groupConverter;
        this.intConverter = intConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => new(
        GameFunctionHelpers.ReadCards(GameFunctionHelpers.Arg(args, 0), cardConverter, groupConverter),
        (Reason) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 1)));

    public LuaValue Handle(Request request) =>
        intConverter.ConvertToScript(gameStateService.TrashCards(request.Cards, request.Reason));
}
