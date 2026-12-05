namespace DCLib.Effects.LuaHost.Functions.Game.Properties;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.GetMatchingCharacters(filter, player, ownLocation, opponentLocation, exclude, ...)</c>: a CharacterGroup of the
/// characters in those locations (relative to <c>player</c>, 0 leaves a side out) for which <c>filter(character, ...)</c>
/// is truthy. A nil filter accepts all, <c>exclude</c> is a CharacterGroup or nil, and any arguments after it are passed
/// on to the filter.
/// </summary>
internal sealed class GetMatchingCharactersFunction : ILuaFunction<GetMatchingCharactersFunction.Request>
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
        IReadOnlyList<GameCharacterId> Exclude,
        LuaValue[] FilterArguments);

    public GetMatchingCharactersFunction(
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
        var exclude = GameFunctionHelpers.Arg(args, 4);
        return new Request(
            filter.Type is LuaValueType.Nil ? null : filter.Read<LuaFunction>(),
            intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 1)),
            (Location) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 2)),
            (Location) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 3)),
            exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
            GameFunctionHelpers.ExtraArguments(args, 5));
    }

    public LuaValue Handle(Request request) =>
        groupConverter.ConvertToScript(
            gameStateService.GetMatchingCharacters(
                (Player) request.Player,
                GameFunctionHelpers.CreateFilter(request.Filter, request.FilterArguments, characterConverter),
                request.OwnLocation,
                request.OpponentLocation,
                request.Exclude));
}
