namespace DCLib.Effects.LuaHost.Functions.Game.Conditions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.IsExistingMatchingCharacter(filter, player, ownLocation, opponentLocation, count, exclude, ...)</c>: whether at least
/// <c>count</c> (nil means 1) characters match, using the same engine query as <c>Game.GetMatchingCharacters</c>.
/// The matching group is not created in Lua, only the count is compared.
/// </summary>
internal sealed class IsExistingMatchingCharacterFunction : ILuaFunction<IsExistingMatchingCharacterFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCharacterId>> groupConverter;
    private readonly IGameStateService gameStateService;

    public record Request(
        LuaFunction? Filter,
        int Player,
        Location OwnLocation,
        Location OpponentLocation,
        int Count,
        IReadOnlyList<GameCharacterId> Exclude,
        LuaValue[] FilterArguments);

    public IsExistingMatchingCharacterFunction(
        ILuaConverter<int> intConverter,
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<IReadOnlyList<GameCharacterId>> groupConverter,
        IGameStateService gameStateService)
    {
        this.intConverter = intConverter;
        this.characterConverter = characterConverter;
        this.groupConverter = groupConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args)
    {
        var filter = GameFunctionHelpers.Arg(args, 0);
        var count = GameFunctionHelpers.Arg(args, 4);
        var exclude = GameFunctionHelpers.Arg(args, 5);
        return new Request(
            filter.Type is LuaValueType.Nil ? null : filter.Read<LuaFunction>(),
            intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 1)),
            (Location) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 2)),
            (Location) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 3)),
            count.Type is LuaValueType.Nil ? 1 : intConverter.ConvertToEngine(count),
            exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
            GameFunctionHelpers.ExtraArguments(args, 6));
    }

    public LuaValue Handle(Request request) =>
        gameStateService.GetMatchingCharacters(
            (Player) request.Player,
            GameFunctionHelpers.CreateFilter(request.Filter, request.FilterArguments, characterConverter),
            request.OwnLocation,
            request.OpponentLocation,
            request.Exclude).Count >= request.Count;
}
