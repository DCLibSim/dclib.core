namespace DCLib.Effects.LuaHost.Functions.Game;

using Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using Exceptions;
using Flags;
using NuLua;

/// <summary>
/// The <c>Game</c> table: engine actions and queries that card scripts call, each mapped to one
/// <see cref="IGameStateService"/> member. Functions that can open an interrupt window or prompt a player are async.
/// </summary>
internal static class LuaGame
{
    // LuaFuncArguments throws past its length, so a missing trailing argument reads as nil.
    private static LuaValue Arg(LuaFuncArguments args, int index) => index < args.Length ? args[index] : LuaValue.Nil;

    // Everything from <paramref name="start"/> on, which scripts pass through to their filter function.
    private static LuaValue[] ExtraArguments(LuaFuncArguments args, int start)
    {
        var extras = new LuaValue[Math.Max(0, args.Length - start)];
        for (var index = 0; index < extras.Length; index++)
        {
            extras[index] = args[start + index];
        }

        return extras;
    }

    // Wraps a Lua filter as an engine filter: filter(character, ...extras), using Lua truthiness (only nil and false are false).
    private static Func<TId, bool> CreateFilter<TId>(
        LuaFunction? filter,
        LuaValue[] extras,
        ILuaConverter<TId> idConverter)
    {
        if (filter is null)
        {
            return _ => true;
        }

        return character =>
        {
            var arguments = new LuaValue[extras.Length + 1];
            arguments[0] = idConverter.ConvertToScript(character);
            Array.Copy(extras, 0, arguments, 1, extras.Length);

            var result = filter.Invoke(arguments);
            return result.Length > 0
                   && result[0].Type is not LuaValueType.Nil
                   && (result[0].Type is not LuaValueType.Boolean || result[0].Read<bool>());
        };
    }

    public static LuaStateBuilder<TState> RegisterGameTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Game")
            .CreateFunction<GetMatchingCharactersFunction, GetMatchingCharactersFunction.Request>("GetMatchingCharacters")
            .CreateFunction<GetMatchingCardsFunction, GetMatchingCardsFunction.Request>("GetMatchingCards")
            .CreateFunction<GetAbilitiesForHandlerWithKeywordFunction, GetAbilitiesForHandlerWithKeywordFunction.Request>("GetAbilitiesForHandlerWithKeyword")
            .CreateFunction<GetAbilitiesForHandlerWithKeywordActionFunction, GetAbilitiesForHandlerWithKeywordActionFunction.Request>("GetAbilitiesForHandlerWithKeywordAction")
            .CreateFunction<GetAbilitiesForHandlerWithTimingFunction, GetAbilitiesForHandlerWithTimingFunction.Request>("GetAbilitiesForHandlerWithTiming")
            .CreateFunction<IsHasAbilitiesWithKeywordActionFunction, IsHasAbilitiesWithKeywordActionFunction.Request>("IsHasAbilitiesWithKeywordAction")
            .CreateFunction<IsExistingMatchingCharacterFunction, IsExistingMatchingCharacterFunction.Request>("IsExistingMatchingCharacter")
            .CreateFunction<PreventDeletionFunction, PreventDeletionFunction.Request>("PreventDeletion")
            .CreateFunction<CanPayCostFunction, CanPayCostFunction.Request>("CanPayCost")
            .CreateFunction<GetMemoryFunction, GetMemoryFunction.Request>("GetMemory")
            .CreateFunction<GetReducedPaidCostFunction, GetReducedPaidCostFunction.Request>("GetReducedPaidCost")
            .CreateFunction<ReducePaidCostFunction, ReducePaidCostFunction.Request>("ReducePaidCost")
            .CreateFunction<SuspendFunction, SuspendFunction.Request>("Suspend")
            .CreateFunction<RevealCardsFunction, RevealCardsFunction.Request>("RevealCards")
            .CreateFunction<UnrevealCardsFunction, UnrevealCardsFunction.Request>("UnrevealCards")
            .CreateFunction<RegisterFlagFunction, RegisterFlagRequest>("RegisterFlag")
            .CreateFunction<GetFlagFunction, GetFlagRequest>("GetFlag")
            .CreateAsyncFunction<SelectMatchingCharacterFunction, SelectMatchingCharacterFunction.Request>("SelectMatchingCharacter")
            .CreateAsyncFunction<SelectCardsFunction, SelectCardsFunction.Request>("SelectCards")
            .CreateAsyncFunction<SelectMatchingCardFunction, SelectMatchingCardFunction.Request>("SelectMatchingCard")
            .CreateAsyncFunction<DeleteFunction, DeleteFunction.Request>("Delete")
            .CreateAsyncFunction<AddSecurityFunction, AddSecurityFunction.Request>("AddSecurity")
            .CreateAsyncFunction<LoadScriptFunction, LoadScriptFunction.Request>("LoadScript")
            .CreateAsyncFunction<DrawCardsFunction, DrawCardsFunction.Request>("DrawCards")
            .CreateFunction<CreateCharacterFunction, CreateCharacterFunction.Request>("CreateCharacter")
            .CreateAsyncFunction<PerformProcedureFunction, ProcedureRequest>("PerformProcedure")
            .CreateAsyncFunction<DnaDigivolveFunction, ProcedureRequest>("DNADigivolve")
            .CreateAsyncFunction<RaiseEventFunction, RaiseEventFunction.Request>("RaiseEvent");
        return builder;
    }

    /// <summary>
    /// <c>Game.GetMatchingCharacters(filter, player, ownLocation, opponentLocation, exclude, ...)</c>: a CharacterGroup of the
    /// characters in those locations (relative to <c>player</c>, 0 leaves a side out) for which <c>filter(character, ...)</c>
    /// is truthy. A nil filter accepts all, <c>exclude</c> is a CharacterGroup or nil, and any arguments after it are passed
    /// on to the filter.
    /// </summary>
    public sealed class GetMatchingCharactersFunction : ILuaFunction<GetMatchingCharactersFunction.Request>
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
            var filter = Arg(args, 0);
            var exclude = Arg(args, 4);
            return new Request(
                filter.Type is LuaValueType.Nil ? null : filter.Read<LuaFunction>(),
                intConverter.ConvertToEngine(Arg(args, 1)),
                (Location) intConverter.ConvertToEngine(Arg(args, 2)),
                (Location) intConverter.ConvertToEngine(Arg(args, 3)),
                exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
                ExtraArguments(args, 5));
        }

        public LuaValue Handle(Request request) =>
            groupConverter.ConvertToScript(
                gameStateService.GetMatchingCharacters(
                    (Player) request.Player,
                    CreateFilter(request.Filter, request.FilterArguments, characterConverter),
                    request.OwnLocation,
                    request.OpponentLocation,
                    request.Exclude));
    }

    /// <summary>
    /// <c>Game.GetMatchingCards(filter, player, ownLocation, opponentLocation, exclude, ...)</c>: a CardGroup of the cards in those
    /// locations (relative to <c>player</c>, 0 leaves a side out) for which <c>filter(card, ...)</c> is truthy. A nil filter accepts
    /// all, <c>exclude</c> is a CardGroup or nil, and any arguments after it are passed on to the filter.
    /// </summary>
    public sealed class GetMatchingCardsFunction : ILuaFunction<GetMatchingCardsFunction.Request>
    {
        private readonly ILuaConverter<int> intConverter;
        private readonly ILuaConverter<GameCardId> cardConverter;
        private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
        private readonly IGameStateService gameStateService;

        public record Request(
            LuaFunction? Filter,
            int Player,
            Location OwnLocation,
            Location OpponentLocation,
            IReadOnlyList<GameCardId> Exclude,
            LuaValue[] FilterArguments);

        public GetMatchingCardsFunction(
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
            var filter = Arg(args, 0);
            var exclude = Arg(args, 4);
            return new Request(
                filter.Type is LuaValueType.Nil ? null : filter.Read<LuaFunction>(),
                intConverter.ConvertToEngine(Arg(args, 1)),
                (Location) intConverter.ConvertToEngine(Arg(args, 2)),
                (Location) intConverter.ConvertToEngine(Arg(args, 3)),
                exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
                ExtraArguments(args, 5));
        }

        public LuaValue Handle(Request request) =>
            groupConverter.ConvertToScript(
                gameStateService.GetMatchingCards(
                    (Player) request.Player,
                    CreateFilter(request.Filter, request.FilterArguments, cardConverter),
                    request.OwnLocation,
                    request.OpponentLocation,
                    request.Exclude));
    }

    /// <summary>
    /// <c>Game.IsExistingMatchingCharacter(filter, player, ownLocation, opponentLocation, count, exclude, ...)</c>: whether at least
    /// <c>count</c> (nil means 1) characters match, using the same engine query as <c>Game.GetMatchingCharacters</c>.
    /// The matching group is not created in Lua, only the count is compared.
    /// </summary>
    public sealed class IsExistingMatchingCharacterFunction : ILuaFunction<IsExistingMatchingCharacterFunction.Request>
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
            var filter = Arg(args, 0);
            var count = Arg(args, 4);
            var exclude = Arg(args, 5);
            return new Request(
                filter.Type is LuaValueType.Nil ? null : filter.Read<LuaFunction>(),
                intConverter.ConvertToEngine(Arg(args, 1)),
                (Location) intConverter.ConvertToEngine(Arg(args, 2)),
                (Location) intConverter.ConvertToEngine(Arg(args, 3)),
                count.Type is LuaValueType.Nil ? 1 : intConverter.ConvertToEngine(count),
                exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
                ExtraArguments(args, 6));
        }

        public LuaValue Handle(Request request) =>
            gameStateService.GetMatchingCharacters(
                (Player) request.Player,
                CreateFilter(request.Filter, request.FilterArguments, characterConverter),
                request.OwnLocation,
                request.OpponentLocation,
                request.Exclude).Count >= request.Count;
    }

    /// <summary>
    /// <c>Game.PreventDeletion(character, reason)</c>: from an interrupting ability, stops the character being deleted.
    /// Returns whether it was prevented. The reason is accepted for script readability and is not needed by the engine.
    /// </summary>
    public sealed class PreventDeletionFunction : ILuaFunction<PreventDeletionFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IGameStateService gameStateService;

        public record Request([LuaFuncArgument(0)] GameCharacterId Character);

        public PreventDeletionFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
        {
            this.argumentsReader = argumentsReader;
            this.gameStateService = gameStateService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => gameStateService.PreventDeletion(request.Character);
    }

    /// <summary>
    /// <c>Game.CanPayCost(player, cost)</c>: whether the player can pay the memory cost, as the engine's own rule says
    /// (<see cref="IGameStateService.CanPayCost"/>). Scripts use it instead of working the memory limit out themselves.
    /// </summary>
    public sealed class CanPayCostFunction : ILuaFunction<CanPayCostFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IGameStateService gameStateService;

        public record Request([LuaFuncArgument(0)] int Player, [LuaFuncArgument(1)] int Cost);

        public CanPayCostFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
        {
            this.argumentsReader = argumentsReader;
            this.gameStateService = gameStateService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => gameStateService.CanPayCost((Player) request.Player, request.Cost);
    }

    /// <summary><c>Game.GetMemory(player)</c>: the player's memory from their own perspective (-10 to 10). Lua utilities build affordability checks on it.</summary>
    public sealed class GetMemoryFunction : ILuaFunction<GetMemoryFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IGameStateService gameStateService;

        public record Request([LuaFuncArgument(0)] int Player);

        public GetMemoryFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
        {
            this.argumentsReader = argumentsReader;
            this.gameStateService = gameStateService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => LuaValue.FromNumber(gameStateService.GetMemory((Player) request.Player));
    }

    /// <summary>
    /// <c>Game.GetReducedPaidCost(trigger)</c>: how far the paid cost of the play being interrupted has come down so far, including what the earlier
    /// window of the same play gave. <c>trigger</c> is the window that is open (<c>TRIGGER_PLAYED</c> or <c>TRIGGER_PLAYING_RULE</c>); outside it the result is 0.
    /// </summary>
    public sealed class GetReducedPaidCostFunction : ILuaFunction<GetReducedPaidCostFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IGameStateService gameStateService;

        public record Request([LuaFuncArgument(0)] int Trigger);

        public GetReducedPaidCostFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
        {
            this.argumentsReader = argumentsReader;
            this.gameStateService = gameStateService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => LuaValue.FromNumber(gameStateService.GetReducedPaidCost((TriggerEvent) request.Trigger));
    }

    /// <summary>
    /// <c>Game.ReducePaidCost(trigger, amount)</c>: reduces the paid memory cost of the play being interrupted. <c>trigger</c> is the window that is open
    /// (<c>TRIGGER_PLAYED</c> or <c>TRIGGER_PLAYING_RULE</c>). Returns whether the cost was reduced, which is false outside that window.
    /// </summary>
    public sealed class ReducePaidCostFunction : ILuaFunction<ReducePaidCostFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IGameStateService gameStateService;

        public record Request([LuaFuncArgument(0)] int Trigger, [LuaFuncArgument(1)] int Amount);

        public ReducePaidCostFunction(ILuaFuncArgumentsReader argumentsReader, IGameStateService gameStateService)
        {
            this.argumentsReader = argumentsReader;
            this.gameStateService = gameStateService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => gameStateService.ReducePaidCost((TriggerEvent) request.Trigger, request.Amount);
    }

    /// <summary><c>Game.Suspend(character)</c>: suspends the character. Returns whether it was suspended (false if it already was).</summary>
    public sealed class SuspendFunction : ILuaFunction<SuspendFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request([LuaFuncArgument(0)] GameCharacterId Character);

        public SuspendFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => characterService.Suspend(request.Character);
    }

    /// <summary>
    /// <c>Game.Delete(group, reason)</c>: deletes the characters in a CharacterGroup, including any interrupt windows,
    /// and returns how many were deleted.
    /// </summary>
    public sealed class DeleteFunction : IAsyncLuaFunction<DeleteFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ILuaConverter<int> intConverter;
        private readonly IGameStateService gameStateService;

        public record Request(
            [LuaFuncArgument(0)] IReadOnlyList<GameCharacterId> Characters,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Reason Reason);

        public DeleteFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ILuaConverter<int> intConverter,
            IGameStateService gameStateService)
        {
            this.argumentsReader = argumentsReader;
            this.intConverter = intConverter;
            this.gameStateService = gameStateService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
            intConverter.ConvertToScript(
                await gameStateService.DeleteCharacters(request.Characters, request.Reason, cancellationToken));
    }

    /// <summary>
    /// <c>Game.DrawCards(player, count)</c>: <c>player</c> draws <c>count</c> cards from the top of their deck.
    /// Returns how many were drawn, which is fewer than <c>count</c> when the deck runs out.
    /// </summary>
    public sealed class DrawCardsFunction : IAsyncLuaFunction<DrawCardsFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ILuaConverter<int> intConverter;
        private readonly IGameStateService gameStateService;

        public record Request(
            [LuaFuncArgument(0)] int Player,
            [LuaFuncArgument(1)] int Count);

        public DrawCardsFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ILuaConverter<int> intConverter,
            IGameStateService gameStateService)
        {
            this.argumentsReader = argumentsReader;
            this.intConverter = intConverter;
            this.gameStateService = gameStateService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
            intConverter.ConvertToScript(
                await gameStateService.DrawCards((Player) request.Player, request.Count, cancellationToken));
    }

    /// <summary>
    /// <c>Game.RevealCards(cards)</c>: reveals the cards, a CardGroup (or a single card), where they are. A revealed card has not moved, but it is
    /// not part of its zone's contents (it is not counted and cannot be targeted) until <c>Game.UnrevealCards</c> or until it moves.
    /// Any card can be revealed, in any zone. Returns how many cards were newly revealed.
    /// </summary>
    public sealed class RevealCardsFunction : ILuaFunction<RevealCardsFunction.Request>
    {
        private readonly ILuaConverter<int> intConverter;
        private readonly ILuaConverter<GameCardId> cardConverter;
        private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
        private readonly IGameStateService gameStateService;

        public record Request(IReadOnlyList<GameCardId> Cards);

        public RevealCardsFunction(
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

        public Request Decode(LuaFuncArguments args) => new(ReadCards(Arg(args, 0), cardConverter, groupConverter));

        public LuaValue Handle(Request request) => intConverter.ConvertToScript(gameStateService.RevealCards(request.Cards));
    }

    /// <summary>
    /// <c>Game.UnrevealCards(cards)</c>: ends the reveal of the cards, a CardGroup (or a single card), without moving them. They are part of their
    /// zone's contents again. Returns how many cards stopped being revealed.
    /// </summary>
    public sealed class UnrevealCardsFunction : ILuaFunction<UnrevealCardsFunction.Request>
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

        public Request Decode(LuaFuncArguments args) => new(ReadCards(Arg(args, 0), cardConverter, groupConverter));

        public LuaValue Handle(Request request) => intConverter.ConvertToScript(gameStateService.UnrevealCards(request.Cards));
    }

    // A single card (userdata) or a CardGroup.
    private static IReadOnlyList<GameCardId> ReadCards(
        LuaValue cards,
        ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<IReadOnlyList<GameCardId>> groupConverter) =>
        cards.Type is LuaValueType.UserData ? [cardConverter.ConvertToEngine(cards)] : groupConverter.ConvertToEngine(cards);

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
    public class PerformProcedureFunction : IAsyncLuaFunction<ProcedureRequest>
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
            if (!Arg(args, 0).TryRead<LuaTable>(out var table))
            {
                throw new InvalidLuaDataTypeException<ProcedureRequest>(Arg(args, 0));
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

    /// <summary>
    /// <c>Game.DNADigivolve({ player, handler, cards, characters, skip_requirements, override_cost })</c>: <c>Game.PerformProcedure</c> for a DNA
    /// Digivolution. It is the same function with the trigger event fixed to Digivolved and the reason modifier to DNA Digivolve
    /// (<c>TRIGGER_DIGIVOLVED</c> and <c>REASON_DNA_DIGIVOLVE</c>), so the script does not give them: the engine finds the card's DNA Digivolution
    /// Procedure itself.
    /// </summary>
    public sealed class DnaDigivolveFunction : PerformProcedureFunction
    {
        public DnaDigivolveFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ILuaConverter<GameCardId> cardConverter,
            ILuaConverter<IReadOnlyList<GameCardId>> cardGroupConverter,
            ILuaConverter<GameCharacterId> characterConverter,
            ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter,
            IGameStateService gameStateService)
            : base(argumentsReader, cardConverter, cardGroupConverter, characterConverter, characterGroupConverter, gameStateService)
        {
        }

        protected override TriggerEvent? FixedTrigger => TriggerEvent.Digivolved;

        protected override Reason? FixedReason => Reason.DnaDigivolve;
    }

    /// <summary>The table fields every Game.PerformProcedure style function reads. The targets are read from the same table by hand.</summary>
    public record ProcedureTable(
        [LuaTableField("player", typeof(ILuaConverter<int>))] int Player,
        [LuaTableField("handler")] GameCardId Handler,
        [LuaTableField("trigger", typeof(ILuaConverter<int>), false)] TriggerEvent? Trigger,
        [LuaTableField("reason", typeof(ILuaConverter<int>), false)] Reason? Reason,
        [LuaTableField("override_cost", typeof(ILuaConverter<int>), false)] int? OverrideCost);

    public record ProcedureRequest(
        Player Player,
        GameCardId Handler,
        TriggerEvent Trigger,
        Reason Reason,
        IReadOnlyList<GameCardId> Cards,
        IReadOnlyList<GameCharacterId> Characters,
        bool SkipRequirements,
        int? OverrideCost);

    /// <summary>
    /// <c>Game.CreateCharacter(card, player, location)</c>: creates a new character from the card on <c>player</c>'s field in <c>location</c>
    /// (such as LOCATION_BATTLE_AREA), and returns it, or nil if it could not be created. It is only the creation: it does not raise the play
    /// trigger, which is what makes it suitable for DNA Digivolution. The new character is Unsuspended.
    /// </summary>
    public sealed class CreateCharacterFunction : ILuaFunction<CreateCharacterFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ILuaConverter<GameCharacterId> characterConverter;
        private readonly ICharacterService characterService;

        public record Request(
            [LuaFuncArgument(0)] GameCardId CardId,
            [LuaFuncArgument(1)] int Player,
            [LuaFuncArgument(2)] int Location);

        public CreateCharacterFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ILuaConverter<GameCharacterId> characterConverter,
            ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterConverter = characterConverter;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request)
        {
            var created = characterService.CreateCharacter(request.CardId, (Player) request.Player, (Location) request.Location);
            return created is { } id ? characterConverter.ConvertToScript(id) : LuaValue.Nil;
        }
    }

    /// <summary>
    /// <c>Game.LoadScript(name)</c>: reads the named script through the host's <see cref="ILuaScriptSource"/> and runs it in this state,
    /// waiting for it to finish, so a loaded script can load further scripts. Each name is loaded once per state: it returns
    /// true when it ran the script, and false when the script had already been loaded (or is still loading, which is how two
    /// scripts that load each other avoid looping). It can be called from <c>Initialise.lua</c>, a card script's body, or an operation, but not
    /// from <c>value</c>, <c>target</c> or <c>condition</c>, which the engine calls synchronously.
    /// </summary>
    public sealed class LoadScriptFunction : IAsyncLuaFunction<LoadScriptFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly LuaStateAccessor stateAccessor;
        private readonly ILuaScriptSource? scriptSource;

        // This function is scoped, so there is one set per Lua state.
        private readonly HashSet<string> loadedScripts = new(StringComparer.Ordinal);

        public record Request([LuaFuncArgument(0)] string Name);

        public LoadScriptFunction(
            ILuaFuncArgumentsReader argumentsReader,
            LuaStateAccessor stateAccessor,
            ILuaScriptSource? scriptSource = null)
        {
            this.argumentsReader = argumentsReader;
            this.stateAccessor = stateAccessor;
            this.scriptSource = scriptSource;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
        {
            var name = ValidateName(request.Name);
            if (loadedScripts.Contains(name))
            {
                return false;
            }

            var source = scriptSource
                ?? throw new InvalidOperationException("Game.LoadScript needs an ILuaScriptSource: register one next to AddDcLibLuaHost.");
            var script = await source.ReadAsync(name, cancellationToken) ?? throw new LuaScriptNotFoundException(name);
            var state = stateAccessor.State ?? throw new InvalidOperationException("The Lua state is not initialized.");

            // Marked before it runs, so a script that (indirectly) loads itself does not recurse.
            loadedScripts.Add(name);
            await LuaScriptRunner.RunAsync(state, script, cancellationToken);
            return true;
        }

        private static string ValidateName(string name)
        {
            var valid = !string.IsNullOrWhiteSpace(name)
                && !name.Contains('\\')
                && !name.Contains(':')
                && !name.StartsWith('/')
                && name.Split('/').All(segment => segment.Length > 0 && segment != "." && segment != "..");
            return valid ? name : throw new InvalidLuaScriptNameException(name);
        }
    }

    /// <summary>
    /// <c>Game.AddSecurity(cards, player, reason, facing)</c>: places the cards, a CardGroup (or a single card), on top of <c>player</c>'s
    /// security, in order. <c>facing</c> is optional: nil (the default, face-down in security), <c>FACING_FACE_UP</c> or
    /// <c>FACING_FACE_DOWN</c>. Returns whether at least one card was placed.
    /// </summary>
    public sealed class AddSecurityFunction : IAsyncLuaFunction<AddSecurityFunction.Request>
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
            var cards = Arg(args, 0);
            return new Request(
                cards.Type is LuaValueType.UserData ? [cardConverter.ConvertToEngine(cards)] : groupConverter.ConvertToEngine(cards),
                intConverter.ConvertToEngine(Arg(args, 1)),
                (Reason) intConverter.ConvertToEngine(Arg(args, 2)),
                Arg(args, 3).Type is LuaValueType.Nil ? null : (CardFacing) intConverter.ConvertToEngine(Arg(args, 3)));
        }

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
            await gameStateService.AddSecurity(request.Cards, (Player) request.Player, request.Reason, 0, request.Facing, cancellationToken) > 0;
    }

    /// <summary>
    /// <c>Game.SelectMatchingCharacter(player, filter, referencePlayer, ownLocation, opponentLocation, min, max, exclude, ...)</c>:
    /// asks <c>player</c> to choose between <c>min</c> and <c>max</c> characters for which <c>filter(character, ...)</c> is truthy
    /// (a nil filter accepts all), and returns them as a CharacterGroup. Locations are relative to <c>player</c>;
    /// <c>referencePlayer</c> is accepted for script compatibility, and <c>player</c> is used for both. <c>exclude</c>
    /// is a CharacterGroup or nil, and any arguments after it are passed on to the filter.
    /// </summary>
    public sealed class SelectMatchingCharacterFunction : IAsyncLuaFunction<SelectMatchingCharacterFunction.Request>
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
            var filter = Arg(args, 1);
            var exclude = Arg(args, 7);
            return new Request(
                intConverter.ConvertToEngine(Arg(args, 0)),
                filter.Type is LuaValueType.Nil ? null : filter.Read<LuaFunction>(),
                (Location) intConverter.ConvertToEngine(Arg(args, 3)),
                (Location) intConverter.ConvertToEngine(Arg(args, 4)),
                intConverter.ConvertToEngine(Arg(args, 5)),
                intConverter.ConvertToEngine(Arg(args, 6)),
                exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
                ExtraArguments(args, 8));
        }

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
        {
            // The engine runs this filter before it first awaits, while the script is still inside this call.
            var matches = CreateFilter(request.Filter, request.FilterArguments, characterConverter);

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

    /// <summary>
    /// <c>Game.SelectMatchingCard(player, filter, referencePlayer, ownLocation, opponentLocation, min, max, exclude, ...)</c>:
    /// asks <c>player</c> to choose between <c>min</c> and <c>max</c> cards for which <c>filter(card, ...)</c> is truthy
    /// (a nil filter accepts all), and returns them as a CardGroup. Locations are relative to <c>player</c>;
    /// <c>referencePlayer</c> is accepted for script compatibility, and <c>player</c> is used for both. <c>exclude</c>
    /// is a CardGroup or nil, and any arguments after it are passed on to the filter.
    /// </summary>
    public sealed class SelectMatchingCardFunction : IAsyncLuaFunction<SelectMatchingCardFunction.Request>
    {
        private readonly ILuaConverter<int> intConverter;
        private readonly ILuaConverter<GameCardId> cardConverter;
        private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
        private readonly IGameStateService gameStateService;

        public record Request(
            int Player,
            LuaFunction? Filter,
            Location OwnLocation,
            Location OpponentLocation,
            int Min,
            int Max,
            IReadOnlyList<GameCardId> Exclude,
            LuaValue[] FilterArguments);

        public SelectMatchingCardFunction(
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
            var filter = Arg(args, 1);
            var exclude = Arg(args, 7);
            return new Request(
                intConverter.ConvertToEngine(Arg(args, 0)),
                filter.Type is LuaValueType.Nil ? null : filter.Read<LuaFunction>(),
                (Location) intConverter.ConvertToEngine(Arg(args, 3)),
                (Location) intConverter.ConvertToEngine(Arg(args, 4)),
                intConverter.ConvertToEngine(Arg(args, 5)),
                intConverter.ConvertToEngine(Arg(args, 6)),
                exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
                ExtraArguments(args, 8));
        }

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
        {
            // The engine runs this filter before it first awaits, while the script is still inside this call.
            var matches = CreateFilter(request.Filter, request.FilterArguments, cardConverter);

            var selected = await gameStateService.SelectTargetCard(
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

    /// <summary>
    /// <c>Game.SelectCards(player, cards, min, max)</c>: asks <c>player</c> to choose between <c>min</c> and <c>max</c> of the cards in a CardGroup
    /// that is already in hand, and returns the chosen ones as a CardGroup. When exactly as many cards as <c>min</c> can be chosen, they are all
    /// returned without asking. The cards may be in the player's hand or in the battle area, which includes the cards under a character.
    /// </summary>
    public sealed class SelectCardsFunction : IAsyncLuaFunction<SelectCardsFunction.Request>
    {
        private readonly ILuaConverter<int> intConverter;
        private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
        private readonly IGameStateService gameStateService;

        public record Request(int Player, IReadOnlyList<GameCardId> Cards, int Min, int Max);

        public SelectCardsFunction(
            ILuaConverter<int> intConverter,
            ILuaConverter<IReadOnlyList<GameCardId>> groupConverter,
            IGameStateService gameStateService)
        {
            this.intConverter = intConverter;
            this.groupConverter = groupConverter;
            this.gameStateService = gameStateService;
        }

        public Request Decode(LuaFuncArguments args) => new(
            intConverter.ConvertToEngine(Arg(args, 0)),
            groupConverter.ConvertToEngine(Arg(args, 1)),
            intConverter.ConvertToEngine(Arg(args, 2)),
            intConverter.ConvertToEngine(Arg(args, 3)));

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
        {
            // Offer only the group's cards, by filtering on membership, because the engine selects by location and filter rather than from a list.
            var selected = await gameStateService.SelectTargetCard(
                (Player) request.Player,
                request.Cards.Contains,
                Location.Hand | Location.BattleArea,
                Location.Unknown,
                request.Min,
                request.Max,
                [],
                cancellationToken);
            return groupConverter.ConvertToScript(selected);
        }
    }

    /// <summary>
    /// <c>Game.GetAbilitiesForHandlerWithKeyword(handler, keyword)</c>: the handler's abilities (a character, or a card) that <em>are</em> the keyword,
    /// including abilities from its other cards, as a plain Lua array of abilities. Not filtered by location.
    /// </summary>
    public sealed class GetAbilitiesForHandlerWithKeywordFunction : ILuaFunction<GetAbilitiesForHandlerWithKeywordFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ILuaConverter<IReadOnlyList<AbilityId>> groupConverter;
        private readonly IAbilityService abilityService;

        public record Request(
            [LuaFuncArgument(0)] AbilityHandler Handler,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] AbilityKeyword Keyword);

        public GetAbilitiesForHandlerWithKeywordFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ILuaConverter<IReadOnlyList<AbilityId>> groupConverter,
            IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.groupConverter = groupConverter;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            groupConverter.ConvertToScript(abilityService.GetAbilitiesForHandlerWithKeyword(request.Handler, request.Keyword));
    }

    /// <summary>
    /// <c>Game.GetAbilitiesForHandlerWithKeywordAction(handler, action)</c>: the handler's abilities (a character, or a card) that <em>perform</em> every
    /// keyword action in <c>action</c>, as a plain Lua array of abilities. Not filtered by location.
    /// </summary>
    public sealed class GetAbilitiesForHandlerWithKeywordActionFunction : ILuaFunction<GetAbilitiesForHandlerWithKeywordActionFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ILuaConverter<IReadOnlyList<AbilityId>> groupConverter;
        private readonly IAbilityService abilityService;

        public record Request(
            [LuaFuncArgument(0)] AbilityHandler Handler,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] EffectKeyword KeywordAction);

        public GetAbilitiesForHandlerWithKeywordActionFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ILuaConverter<IReadOnlyList<AbilityId>> groupConverter,
            IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.groupConverter = groupConverter;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            groupConverter.ConvertToScript(abilityService.GetAbilitiesForHandlerWithKeywordAction(request.Handler, request.KeywordAction));
    }

    /// <summary>
    /// <c>Game.IsHasAbilitiesWithKeywordAction(handler, action)</c>: whether the handler (a character, or a card) has any ability that <em>performs</em> every
    /// keyword action in <c>action</c>. Not filtered by location.
    /// </summary>
    public sealed class IsHasAbilitiesWithKeywordActionFunction : ILuaFunction<IsHasAbilitiesWithKeywordActionFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly IAbilityService abilityService;

        public record Request(
            [LuaFuncArgument(0)] AbilityHandler Handler,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] EffectKeyword KeywordAction);

        public IsHasAbilitiesWithKeywordActionFunction(ILuaFuncArgumentsReader argumentsReader, IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            abilityService.GetAbilitiesForHandlerWithKeywordAction(request.Handler, request.KeywordAction).Count > 0;
    }

    /// <summary>
    /// <c>Game.GetAbilitiesForHandlerWithTiming(handler, timing)</c>: the handler's abilities (a character, or a card) that have the timing, including
    /// abilities from its other cards, as a plain Lua array of abilities. Not filtered by location.
    /// </summary>
    public sealed class GetAbilitiesForHandlerWithTimingFunction : ILuaFunction<GetAbilitiesForHandlerWithTimingFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ILuaConverter<IReadOnlyList<AbilityId>> groupConverter;
        private readonly IAbilityService abilityService;

        public record Request(
            [LuaFuncArgument(0)] AbilityHandler Handler,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Timing Timing);

        public GetAbilitiesForHandlerWithTimingFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ILuaConverter<IReadOnlyList<AbilityId>> groupConverter,
            IAbilityService abilityService)
        {
            this.argumentsReader = argumentsReader;
            this.groupConverter = groupConverter;
            this.abilityService = abilityService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            groupConverter.ConvertToScript(abilityService.GetAbilitiesForHandlerWithTiming(request.Handler, request.Timing));
    }

    /// <summary>
    /// <c>Game.RaiseEvent(trigger, reason, targetCards, targetCharacters, targetPlayer, reasonAbility, reasonPlayer)</c>: raises a
    /// custom trigger event so abilities listening for it are triggered. <c>trigger</c> is an integer at or above <c>CUSTOM_TRIGGER</c>
    /// and <c>reason</c> is a REASON_* value. Everything after <c>reason</c> is optional. <c>targetCards</c> and <c>targetCharacters</c>
    /// are nil, a single id, or a group, and an ability triggers only if its handler is among them or it has the Field modifier. A card
    /// target also reaches the abilities of the character that card is in.
    /// <c>targetPlayer</c> and <c>reasonPlayer</c> are player numbers, and <c>reasonAbility</c> is an ability id.
    /// </summary>
    public sealed class RaiseEventFunction : IAsyncLuaFunction<RaiseEventFunction.Request>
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
            (TriggerEvent) intConverter.ConvertToEngine(Arg(args, 0)),
            (Reason) intConverter.ConvertToEngine(Arg(args, 1)),
            ReadTargets(Arg(args, 2), cardConverter, cardGroupConverter),
            ReadTargets(Arg(args, 3), characterConverter, characterGroupConverter),
            ReadPlayer(Arg(args, 4)),
            ReadAbility(Arg(args, 5)),
            ReadPlayer(Arg(args, 6)));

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

    /// <summary>
    /// <c>Game.RegisterFlag(player, group [, reset])</c>: registers a flag on a player (0 is the player who started the game, 1 their opponent),
    /// for state that belongs to the player rather than to a card, such as "a Digimon was deleted this turn". <c>group</c> is the script's own flag id
    /// (a whole number, not negative). The optional <c>reset</c> is the event that clears the flag (for example <c>RESET_END_OF_TURN</c>);
    /// without it the flag is never reset. Registering the same flag again adds one to its count. Read it with <c>Game.GetFlag(player, group)</c>.
    /// </summary>
    public sealed class RegisterFlagFunction : RegisterFlagFunctionBase
    {
        private readonly ILuaConverter<int> playerConverter;

        public RegisterFlagFunction(ILuaConverter<int> intConverter, IAbilityService abilityService)
            : base(intConverter, abilityService)
        {
            playerConverter = intConverter;
        }

        protected override AbilityHandler ReadHandler(LuaValue source) => (Player) playerConverter.ConvertToEngine(source);
    }

    /// <summary>
    /// <c>Game.GetFlag(player, group)</c>: how many times the flag has been registered on the player without being reset. 0 means it is not set.
    /// 0 is truthy in Lua, so test it with <c>Game.GetFlag(player, group) &gt; 0</c>.
    /// </summary>
    public sealed class GetFlagFunction : GetFlagFunctionBase
    {
        private readonly ILuaConverter<int> playerConverter;

        public GetFlagFunction(ILuaConverter<int> intConverter, IAbilityService abilityService)
            : base(intConverter, abilityService)
        {
            playerConverter = intConverter;
        }

        protected override AbilityHandler ReadHandler(LuaValue source) => (Player) playerConverter.ConvertToEngine(source);
    }
}
