namespace DCLib.Effects.LuaHost.Functions.Game;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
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
            .CreateFunction<IsExistingMatchingCharacterFunction, IsExistingMatchingCharacterFunction.Request>("IsExistingMatchingCharacter")
            .CreateFunction<PreventDeletionFunction, PreventDeletionFunction.Request>("PreventDeletion")
            .CreateAsyncFunction<SelectMatchingCharacterFunction, SelectMatchingCharacterFunction.Request>("SelectMatchingCharacter")
            .CreateAsyncFunction<SelectMatchingCardFunction, SelectMatchingCardFunction.Request>("SelectMatchingCard")
            .CreateAsyncFunction<DeleteFunction, DeleteFunction.Request>("Delete")
            .CreateAsyncFunction<AddSecurityFunction, AddSecurityFunction.Request>("AddSecurity");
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
                (Location)intConverter.ConvertToEngine(Arg(args, 2)),
                (Location)intConverter.ConvertToEngine(Arg(args, 3)),
                exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
                ExtraArguments(args, 5));
        }

        public LuaValue Handle(Request request) =>
            groupConverter.ConvertToScript(
                gameStateService.GetMatchingCharacters(
                    (Player)request.Player,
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
                (Location)intConverter.ConvertToEngine(Arg(args, 2)),
                (Location)intConverter.ConvertToEngine(Arg(args, 3)),
                exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
                ExtraArguments(args, 5));
        }

        public LuaValue Handle(Request request) =>
            groupConverter.ConvertToScript(
                gameStateService.GetMatchingCards(
                    (Player)request.Player,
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
                (Location)intConverter.ConvertToEngine(Arg(args, 2)),
                (Location)intConverter.ConvertToEngine(Arg(args, 3)),
                count.Type is LuaValueType.Nil ? 1 : intConverter.ConvertToEngine(count),
                exclude.Type is LuaValueType.Nil ? [] : groupConverter.ConvertToEngine(exclude),
                ExtraArguments(args, 6));
        }

        public LuaValue Handle(Request request) =>
            gameStateService.GetMatchingCharacters(
                (Player)request.Player,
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
    /// <c>Game.AddSecurity(cards, player, reason)</c>: places the cards, a CardGroup (or a single card), on top of <c>player</c>'s
    /// security, in order. Returns whether at least one card was placed.
    /// </summary>
    public sealed class AddSecurityFunction : IAsyncLuaFunction<AddSecurityFunction.Request>
    {
        private readonly ILuaConverter<int> intConverter;
        private readonly ILuaConverter<GameCardId> cardConverter;
        private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;
        private readonly IGameStateService gameStateService;

        public record Request(IReadOnlyList<GameCardId> Cards, int Player, Reason Reason);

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
                (Reason)intConverter.ConvertToEngine(Arg(args, 2)));
        }

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
            await gameStateService.AddSecurity(request.Cards, (Player)request.Player, request.Reason, 0, cancellationToken) > 0;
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
                (Location)intConverter.ConvertToEngine(Arg(args, 3)),
                (Location)intConverter.ConvertToEngine(Arg(args, 4)),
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
                (Player)request.Player,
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
                (Location)intConverter.ConvertToEngine(Arg(args, 3)),
                (Location)intConverter.ConvertToEngine(Arg(args, 4)),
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
                (Player)request.Player,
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
}
