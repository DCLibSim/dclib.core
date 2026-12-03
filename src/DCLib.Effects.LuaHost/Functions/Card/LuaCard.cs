namespace DCLib.Effects.LuaHost.Functions.Card;

using Converters.ParameterConverters;
using Converters.TypeConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Data.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Exceptions;
using Flags;
using NuLua;

internal static class LuaCard
{
    public static LuaStateBuilder<TState> RegisterCardTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Card")
            .CreateFunction<IsName, IsName.Request>("IsName")
            .CreateFunction<IsColourFunction, IsColourFunction.Request>("IsColour")
            .CreateFunction<IsLevelFunction, IsLevelFunction.Request>("IsLevel")
            .CreateFunction<GetControllerFunction, GetControllerFunction.Request>("GetController")
            .CreateFunction<GetDpFunction, GetDpFunction.Request>("GetDP")
            .CreateFunction<GetLevelFunction, GetLevelFunction.Request>("GetLevel")
            .CreateFunction<IsTraitFunction, IsTraitFunction.Request>("IsTrait")
            .CreateFunction<GetPlayCostFunction, GetPlayCostFunction.Request>("GetPlayCost")
            .CreateFunction<RegisterFlagFunction, RegisterFlagRequest>("RegisterFlag")
            .CreateFunction<GetFlagFunction, GetFlagRequest>("GetFlag");
        return builder;
    }

    public sealed class IsName : ILuaFunction<IsName.Request>
    {
        private readonly ICardService cardService;
        private readonly ILuaFuncArgumentsReader requestReader;

        public sealed record Request([LuaFuncArgument(0)] GameCardId CardId, [LuaFuncArgument(1)] int Name);

        public IsName(ICardService cardService, ILuaFuncArgumentsReader requestReader)
        {
            this.cardService = cardService;
            this.requestReader = requestReader;
        }

        public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

        public LuaValue Handle(Request request) => cardService.GetNames(request.CardId).Contains(request.Name);
    }

    /// <summary><c>card:IsColour(colour)</c>: whether the colour is one of the colours printed on the card.</summary>
    public sealed class IsColourFunction : ILuaFunction<IsColourFunction.Request>
    {
        private readonly ICardService cardService;
        private readonly ILuaFuncArgumentsReader requestReader;

        public sealed record Request(
            [LuaFuncArgument(0)] GameCardId CardId,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Colour Colour);

        public IsColourFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
        {
            this.cardService = cardService;
            this.requestReader = requestReader;
        }

        public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            (cardService.GetColour(request.CardId) & request.Colour) == request.Colour;
    }

    /// <summary><c>card:IsLevel(level)</c>: whether the card's printed level is the level.</summary>
    public sealed class IsLevelFunction : ILuaFunction<IsLevelFunction.Request>
    {
        private readonly ICardService cardService;
        private readonly ILuaFuncArgumentsReader requestReader;

        public sealed record Request(
            [LuaFuncArgument(0)] GameCardId CardId,
            [LuaFuncArgument(1)] int Level);

        public IsLevelFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
        {
            this.cardService = cardService;
            this.requestReader = requestReader;
        }

        public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

        public LuaValue Handle(Request request) => cardService.GetLevel(request.CardId) == request.Level;
    }

    /// <summary><c>card:GetController()</c>: the player number that controls the card, like <c>character:GetController()</c>.</summary>
    public sealed class GetControllerFunction : ILuaFunction<GetControllerFunction.Request>
    {
        private readonly ICardService cardService;
        private readonly ILuaFuncArgumentsReader requestReader;

        public sealed record Request([LuaFuncArgument(0)] GameCardId CardId);

        public GetControllerFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
        {
            this.cardService = cardService;
            this.requestReader = requestReader;
        }

        public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

        public LuaValue Handle(Request request) => LuaValue.FromNumber((int) cardService.GetController(request.CardId));
    }

    /// <summary><c>card:GetDP()</c>: the DP printed on the card, like <c>character:GetDP()</c>.</summary>
    public sealed class GetDpFunction : ILuaFunction<GetDpFunction.Request>
    {
        private readonly ICardService cardService;
        private readonly ILuaFuncArgumentsReader requestReader;

        public sealed record Request([LuaFuncArgument(0)] GameCardId CardId);

        public GetDpFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
        {
            this.cardService = cardService;
            this.requestReader = requestReader;
        }

        public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

        public LuaValue Handle(Request request) => LuaValue.FromNumber(cardService.GetDp(request.CardId));
    }

    /// <summary><c>card:GetLevel()</c>: the level of the card, or nil if it has none.</summary>
    public sealed class GetLevelFunction : ILuaFunction<GetLevelFunction.Request>
    {
        private readonly ICardService cardService;
        private readonly ILuaFuncArgumentsReader requestReader;

        public sealed record Request([LuaFuncArgument(0)] GameCardId CardId);

        public GetLevelFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
        {
            this.cardService = cardService;
            this.requestReader = requestReader;
        }

        public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            cardService.GetLevel(request.CardId) is { } level ? LuaValue.FromNumber(level) : LuaValue.Nil;
    }

    /// <summary>
    /// <c>card:IsTrait(trait, ...)</c>: whether the card has at least one of the traits (any number of traits can be passed, and one match is enough).
    /// Built on the public service's <see cref="ICardService.GetTraits"/>, so the interpreter does the matching and scripts never see the list.
    /// </summary>
    public sealed class IsTraitFunction : ILuaFunction<IsTraitFunction.Request>
    {
        private readonly ICardService cardService;
        private readonly ILuaConverter<GameCardId> cardConverter;
        private readonly ILuaConverter<int> intConverter;

        public sealed record Request(GameCardId CardId, IReadOnlyList<int> Traits);

        public IsTraitFunction(ICardService cardService, ILuaConverter<GameCardId> cardConverter, ILuaConverter<int> intConverter)
        {
            this.cardService = cardService;
            this.cardConverter = cardConverter;
            this.intConverter = intConverter;
        }

        public Request Decode(LuaFuncArguments args)
        {
            if (args.Length < 2)
            {
                throw new InvalidLuaDataTypeException<Request>("card:IsTrait needs at least one trait.");
            }

            var traits = new List<int>(args.Length - 1);
            for (var index = 1; index < args.Length; index++)
            {
                traits.Add(intConverter.ConvertToEngine(args[index]));
            }

            return new Request(cardConverter.ConvertToEngine(args[0]), traits);
        }

        public LuaValue Handle(Request request)
        {
            var cardTraits = cardService.GetTraits(request.CardId);
            return request.Traits.Any(trait => trait is >= ushort.MinValue and <= ushort.MaxValue && cardTraits.Contains(new Trait((ushort) trait)));
        }
    }

    /// <summary><c>card:GetPlayCost()</c>: the memory cost to play the card, or nil if it cannot be played.</summary>
    public sealed class GetPlayCostFunction : ILuaFunction<GetPlayCostFunction.Request>
    {
        private readonly ICardService cardService;
        private readonly ILuaFuncArgumentsReader requestReader;

        public sealed record Request([LuaFuncArgument(0)] GameCardId CardId);

        public GetPlayCostFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader)
        {
            this.cardService = cardService;
            this.requestReader = requestReader;
        }

        public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            cardService.GetPlayCost(request.CardId) is { } cost ? LuaValue.FromNumber(cost) : LuaValue.Nil;
    }

    /// <summary>
    /// <c>card:RegisterFlag(group [, reset])</c>: registers a flag on the card, the state an Event Hook records for other abilities to read.
    /// <c>group</c> is the script's own flag id (a whole number, not negative). The optional <c>reset</c> is the event that clears the flag
    /// (for example <c>RESET_END_OF_TURN</c>); without it the flag is never reset. Registering the same flag again adds one to its count.
    /// A card and its character are different handlers: read the flag with <c>card:GetFlag(group)</c>.
    /// </summary>
    public sealed class RegisterFlagFunction : RegisterFlagFunctionBase
    {
        private readonly ILuaConverter<GameCardId> cardConverter;

        public RegisterFlagFunction(
            ILuaConverter<GameCardId> cardConverter,
            ILuaConverter<int> intConverter,
            IAbilityService abilityService)
            : base(intConverter, abilityService)
        {
            this.cardConverter = cardConverter;
        }

        protected override AbilityHandler ReadHandler(LuaValue source) => cardConverter.ConvertToEngine(source);
    }

    /// <summary>
    /// <c>card:GetFlag(group)</c>: how many times the flag has been registered on the card without being reset. 0 means it is not set.
    /// 0 is truthy in Lua, so test it with <c>card:GetFlag(group) &gt; 0</c>.
    /// </summary>
    public sealed class GetFlagFunction : GetFlagFunctionBase
    {
        private readonly ILuaConverter<GameCardId> cardConverter;

        public GetFlagFunction(
            ILuaConverter<GameCardId> cardConverter,
            ILuaConverter<int> intConverter,
            IAbilityService abilityService)
            : base(intConverter, abilityService)
        {
            this.cardConverter = cardConverter;
        }

        protected override AbilityHandler ReadHandler(LuaValue source) => cardConverter.ConvertToEngine(source);
    }
}
