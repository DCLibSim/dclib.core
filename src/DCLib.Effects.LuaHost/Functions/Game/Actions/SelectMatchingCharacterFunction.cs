namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.SelectMatchingCharacter(player, filter, referencePlayer, ownLocation, opponentLocation, min, max, exclude, ...)</c>:
/// asks <c>player</c> to choose between <c>min</c> and <c>max</c> characters for which <c>filter(character, ...)</c> is truthy
/// (a nil filter accepts all), and returns them as a CharacterGroup. Locations are relative to <c>player</c>;
/// <c>referencePlayer</c> is accepted for script compatibility, and <c>player</c> is used for both. <c>exclude</c>
/// is a CharacterGroup or nil, and any arguments after it are passed on to the filter.
/// </summary>
internal sealed class SelectMatchingCharacterFunction : IAsyncLuaFunction<SelectMatchingCharacterFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCharacterId>> groupConverter;
    private readonly IGameStateService gameStateService;

    public record Request(
        int Player,
        LuaFunction? Filter,
        Location OwnLocation,
        Location OpponentLocation,
        int Min,
        int Max,
        IReadOnlyList<GameCharacterId> Exclude,
        LuaValue[] FilterArguments);

    public SelectMatchingCharacterFunction(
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
        var filter = GameFunctionHelpers.Arg(args, 1);
        var exclude = GameFunctionHelpers.Arg(args, 7);
        return new Request(
            intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 0)),
            filter.Type is LuaValueType.Nil ? null : filter.Read<LuaFunction>(),
            (Location) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 3)),
            (Location) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 4)),
            intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 5)),
            intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 6)),
            exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
            GameFunctionHelpers.ExtraArguments(args, 8));
    }

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        // The engine runs this filter before it first awaits, while the script is still inside this call.
        var matches = GameFunctionHelpers.CreateFilter(request.Filter, request.FilterArguments, characterConverter);

        var selected = await gameStateService.SelectTargetCharacter(
            (Player) request.Player,
            matches,
            request.OwnLocation,
            request.OpponentLocation,
            request.Min,
            request.Max,
            request.Exclude,
            cancellationToken);
        return groupConverter.ConvertToScript(selected);
    }
}
