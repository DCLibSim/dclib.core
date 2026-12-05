namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.AddSecurity(cards, player, reason, facing)</c>: places the cards, a CardGroup (or a single card), on top of <c>player</c>'s
/// security, in order. <c>facing</c> is optional: nil (the default, face-down in security), <c>FACING_FACE_UP</c> or
/// <c>FACING_FACE_DOWN</c>. Returns whether at least one card was placed.
/// </summary>
internal sealed class AddSecurityFunction : IAsyncLuaFunction<AddSecurityFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
    private readonly IGameStateService gameStateService;

    public record Request(IReadOnlyList<GameCardId> Cards, int Player, Reason Reason, CardFacing? Facing = null);

    public AddSecurityFunction(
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
            intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 1)),
            (Reason) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 2)),
            GameFunctionHelpers.Arg(args, 3).Type is LuaValueType.Nil ? null : (CardFacing) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 3)));
    }

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
        await gameStateService.AddSecurity(request.Cards, (Player) request.Player, request.Reason, 0, request.Facing, cancellationToken) > 0;
}
