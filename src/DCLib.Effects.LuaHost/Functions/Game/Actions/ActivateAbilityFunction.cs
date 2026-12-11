namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

/// <summary>
/// <c>Game.ActivateAbility(ability[, player[, cards[, characters]]])</c>: activates a registered ability directly, with no trigger event.
/// An Option's Use Procedure uses it to activate the Option's Main ability.
/// <c>player</c>, <c>cards</c> and <c>characters</c> are optional and become the target player, target cards and target characters of the event
/// the ability is activated with, which is what its operation is given. <c>player</c> is nil (no target player) or a player
/// number, and <c>cards</c> and <c>characters</c> are each nil (none), a single id or a group. The ability is always activated for its handler's player,
/// whoever <c>player</c> is. The ability has to be activatable where it is: its handler in its location, its count limit and condition met.
/// Returns true if it activated, and false if it could not or its player declined an optional ability.
/// </summary>
internal sealed class ActivateAbilityFunction : IAsyncLuaFunction<ActivateAbilityFunction.Request>
{
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> cardGroupConverter;
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter;
    private readonly ILuaConverter<AbilityId> abilityConverter;
    private readonly ILuaConverter<int> intConverter;
    private readonly IGameStateService gameStateService;

    public record Request(
        AbilityId AbilityId,
        Player? Player,
        IReadOnlyList<GameCardId> Cards,
        IReadOnlyList<GameCharacterId> Characters);

    public ActivateAbilityFunction(
        ILuaConverter<AbilityId> abilityConverter,
        ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<IReadOnlyList<GameCardId>> cardGroupConverter,
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter,
        ILuaConverter<int> intConverter,
        IGameStateService gameStateService)
    {
        this.abilityConverter = abilityConverter;
        this.cardConverter = cardConverter;
        this.cardGroupConverter = cardGroupConverter;
        this.characterConverter = characterConverter;
        this.characterGroupConverter = characterGroupConverter;
        this.intConverter = intConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args)
    {
        var player = GameFunctionHelpers.Arg(args, 1);
        return new Request(
            abilityConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 0)),
            player.Type is LuaValueType.Nil ? null : (Player) intConverter.ConvertToEngine(player),
            ReadTargets(GameFunctionHelpers.Arg(args, 2), cardConverter, cardGroupConverter),
            ReadTargets(GameFunctionHelpers.Arg(args, 3), characterConverter, characterGroupConverter));
    }

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var eventProperties = new EventProperties
        {
            TriggerEvents = [TriggerEvent.None],
            TargetPlayer = request.Player,
            TargetCards = request.Cards,
            TargetCharacters = request.Characters,
            EventReason = Reason.None
        };
        return await gameStateService.ActivateAbility(request.AbilityId, eventProperties, cancellationToken);
    }

    // nil is no targets, a single id is one target, and anything else is a group.
    private static IReadOnlyList<TId> ReadTargets<TId>(
        LuaValue value,
        ILuaConverter<TId> single,
        ILuaConverter<IReadOnlyList<TId>> group) =>
        value.Type switch
        {
            LuaValueType.Nil => [],
            LuaValueType.UserData => [single.ConvertToEngine(value)],
            _ => group.ConvertToEngine(value),
        };
}