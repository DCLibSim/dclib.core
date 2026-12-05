namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.RaiseEvent(trigger, reason, targetCards, targetCharacters, targetPlayer, reasonAbility, reasonPlayer)</c>: raises a
/// custom trigger event so abilities listening for it are triggered. <c>trigger</c> is an integer at or above <c>CUSTOM_TRIGGER</c>
/// and <c>reason</c> is a REASON_* value. Everything after <c>reason</c> is optional. <c>targetCards</c> and <c>targetCharacters</c>
/// are nil, a single id, or a group, and an ability triggers only if its handler is among them or it has the Field modifier. A card
/// target also reaches the abilities of the character that card is in.
/// <c>targetPlayer</c> and <c>reasonPlayer</c> are player numbers, and <c>reasonAbility</c> is an ability id.
/// </summary>
internal sealed class RaiseEventFunction : IAsyncLuaFunction<RaiseEventFunction.Request>
{
    private readonly ILuaConverter<int> intConverter;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> cardGroupConverter;
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter;
    private readonly ILuaConverter<AbilityId> abilityConverter;
    private readonly IGameStateService gameStateService;

    public record Request(
        TriggerEvent Trigger,
        Reason Reason,
        IReadOnlyList<GameCardId> TargetCards,
        IReadOnlyList<GameCharacterId> TargetCharacters,
        Player? TargetPlayer,
        AbilityId? ReasonAbility,
        Player? ReasonPlayer);

    public RaiseEventFunction(
        ILuaConverter<int> intConverter,
        ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<IReadOnlyList<GameCardId>> cardGroupConverter,
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter,
        ILuaConverter<AbilityId> abilityConverter,
        IGameStateService gameStateService)
    {
        this.intConverter = intConverter;
        this.cardConverter = cardConverter;
        this.cardGroupConverter = cardGroupConverter;
        this.characterConverter = characterConverter;
        this.characterGroupConverter = characterGroupConverter;
        this.abilityConverter = abilityConverter;
        this.gameStateService = gameStateService;
    }

    public Request Decode(LuaFuncArguments args) => new(
        (TriggerEvent) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 0)),
        (Reason) intConverter.ConvertToEngine(GameFunctionHelpers.Arg(args, 1)),
        ReadTargets(GameFunctionHelpers.Arg(args, 2), cardConverter, cardGroupConverter),
        ReadTargets(GameFunctionHelpers.Arg(args, 3), characterConverter, characterGroupConverter),
        ReadPlayer(GameFunctionHelpers.Arg(args, 4)),
        ReadAbility(GameFunctionHelpers.Arg(args, 5)),
        ReadPlayer(GameFunctionHelpers.Arg(args, 6)));

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        await gameStateService.RaiseEvent(
            new EventProperties
            {
                TriggerEvents = [request.Trigger],
                EventReason = request.Reason,
                TargetCards = request.TargetCards,
                TargetCharacters = request.TargetCharacters,
                TargetPlayer = request.TargetPlayer,
                ReasonAbility = request.ReasonAbility,
                ReasonPlayer = request.ReasonPlayer,
            },
            cancellationToken);
        return LuaValue.Nil;
    }

    // nil is no player, anything else is a player number.
    private Player? ReadPlayer(LuaValue value) =>
        value.Type is LuaValueType.Nil ? null : (Player) intConverter.ConvertToEngine(value);

    // nil is no ability, anything else is an ability id.
    private AbilityId? ReadAbility(LuaValue value) =>
        value.Type is LuaValueType.Nil ? null : abilityConverter.ConvertToEngine(value);

    // nil is no target, a single id is a one-item list, and anything else is read as a group.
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
