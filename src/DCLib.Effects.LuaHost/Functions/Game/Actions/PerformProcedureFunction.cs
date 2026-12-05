namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using Exceptions;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game;

/// <summary>
/// <c>Game.PerformProcedure({ player, handler, trigger, reason, cards, characters, skip_requirements, override_cost })</c>: performs a Procedure
/// of the card <c>handler</c>, found from the trigger event and exact reason modifier it is given and not from an ability. An effect uses it
/// to perform a Procedure the card registers differently, such as Blast DNA Digivolution performing the card's DNA Digivolution with a card
/// from the hand.
/// <c>player</c> is the player performing it. The engine finds the Procedures of <c>handler</c> that are valid for <c>trigger</c> and
/// <c>reason</c> and their targets, and if more than one is valid the player chooses. The chosen Procedure pays its cost, runs its own
/// operation, and raises its event once it succeeds.
/// <c>cards</c> and <c>characters</c> are each nil, a single id or a group: the targets the Procedure is performed with.
/// <c>skip_requirements</c> (default false) skips the Procedure's activation condition and target function when it is found, for an effect that
/// has already made sure its targets are acceptable. <c>override_cost</c> (optional) is a memory cost that replaces the Procedure's own.
/// It returns true if the Procedure succeeded.
/// </summary>
internal class PerformProcedureFunction : IAsyncLuaFunction<ProcedureRequest>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly ILuaConverter<GameCardId> cardConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCardId>> cardGroupConverter;
    private readonly ILuaConverter<GameCharacterId> characterConverter;
    private readonly ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter;
    private readonly IGameStateService gameStateService;

    public PerformProcedureFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<IReadOnlyList<GameCardId>> cardGroupConverter,
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter,
        IGameStateService gameStateService)
    {
        this.argumentsReader = argumentsReader;
        this.cardConverter = cardConverter;
        this.cardGroupConverter = cardGroupConverter;
        this.characterConverter = characterConverter;
        this.characterGroupConverter = characterGroupConverter;
        this.gameStateService = gameStateService;
    }

    public ProcedureRequest Decode(LuaFuncArguments args)
    {
        if (!GameFunctionHelpers.Arg(args, 0).TryRead<LuaTable>(out var table))
        {
            throw new InvalidLuaDataTypeException<ProcedureRequest>(GameFunctionHelpers.Arg(args, 0));
        }

        var procedure = argumentsReader.ReadTable<ProcedureTable>(table);
        var skipRequirements = table["skip_requirements"];
        return new ProcedureRequest(
            (Player) procedure.Player,
            procedure.Handler,
            FixedTrigger ?? procedure.Trigger
                ?? throw new InvalidLuaDataTypeException<ProcedureRequest>("A Procedure needs a 'trigger' (the trigger event it raises)."),
            FixedReason ?? procedure.Reason
                ?? throw new InvalidLuaDataTypeException<ProcedureRequest>("A Procedure needs a 'reason' (its exact reason modifier)."),
            ReadTargets(table["cards"], cardConverter, cardGroupConverter),
            ReadTargets(table["characters"], characterConverter, characterGroupConverter),
            skipRequirements.Type is not LuaValueType.Nil && skipRequirements.Read<bool>(),
            procedure.OverrideCost);
    }

    public async ValueTask<LuaValue> HandleAsync(ProcedureRequest request, CancellationToken cancellationToken) =>
        await gameStateService.PerformProcedure(
            request.Player,
            request.Handler,
            request.Trigger,
            request.Reason,
            request.Cards,
            request.Characters,
            request.SkipRequirements,
            request.OverrideCost,
            cancellationToken);

    /// <summary>The trigger event a re-mapped function fixes, or null if the script gives it.</summary>
    protected virtual TriggerEvent? FixedTrigger => null;

    /// <summary>The reason modifier a re-mapped function fixes, or null if the script gives it.</summary>
    protected virtual Reason? FixedReason => null;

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
