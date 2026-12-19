namespace DCLib.Effects.LuaHost.Functions.Group;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Functions.Game;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Builder;
using Microsoft.Extensions.DependencyInjection;
using NuLua;

/// <summary>
/// <c>group:Select(filter, min, max, exclude)</c> on a CardGroup: the controller of the group's cards chooses between min and max of those the
/// filter accepts. The cards must be on the field or in a hand.
/// </summary>
internal sealed class SelectFromGroupFunction : IAsyncLuaFunction<SelectFromGroupFunction.Request>
{
    // The engine services are resolved on use: the group tables are registered by builds that have no engine behind them.
    private readonly IServiceProvider serviceProvider;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
    private readonly ILuaConverter<int> intConverter;

    public record Request(IReadOnlyList<GameCardId> Cards, LuaFunction? Filter, int Min, int Max, IReadOnlyList<GameCardId> Exclude);

    public SelectFromGroupFunction(IServiceProvider serviceProvider, ILuaConverter<GameCardId> cardConverter, ILuaConverter<IReadOnlyList<GameCardId>> groupConverter, ILuaConverter<int> intConverter)
    {
        this.serviceProvider = serviceProvider;
        this.cardConverter = cardConverter;
        this.groupConverter = groupConverter;
        this.intConverter = intConverter;
    }

    public Request Decode(LuaFuncArguments args) => new(
        groupConverter.ConvertToEngine(args[0]),
        GameFunctionHelpers.Arg(args, 1) is { Type: LuaValueType.Function } filter ? filter.Read<LuaFunction>() : null,
        intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 2)),
        intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 3)),
        GameFunctionHelpers.Arg(args, 4) is { Type: not LuaValueType.Nil } exclude
            ? GameFunctionHelpers.ReadCards(exclude, cardConverter, groupConverter)
            : []);

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        if (request.Cards.Count == 0)
        {
            return groupConverter.ConvertToScript([]);
        }

        var cardService = serviceProvider.GetRequiredService<ICardService>();
        var gameStateService = serviceProvider.GetRequiredService<IGameStateService>();
        var accepts = GameFunctionHelpers.CreateFilter(request.Filter, [], cardConverter);
        var selected = await gameStateService.SelectTargetCard(
            cardService.GetController(request.Cards[0]),
            card => request.Cards.Contains(card) && accepts(card),
            Location.Hand | Location.BattleArea,
            Location.Unknown,
            request.Min,
            request.Max,
            request.Exclude,
            cancellationToken);
        return groupConverter.ConvertToScript(selected);
    }
}
