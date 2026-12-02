namespace DCLib.Effects.LuaHost.Functions.Card;

using Converters.ParameterConverters;
using Converters.TypeConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Data.Types;
using DCLib.Effects.LuaHost.Builder;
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
            .CreateFunction<GetTraitsFunction, GetTraitsFunction.Request>("GetTraits")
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
    /// <c>card:GetTraits()</c>: a plain array of the card's trait numbers. A script asks its own questions of the list;
    /// <c>card:HasTrait(trait)</c> is written in Lua (CardMethods.lua) on top of this.
    /// </summary>
    public sealed class GetTraitsFunction : ILuaFunction<GetTraitsFunction.Request>
    {
        private readonly ICardService cardService;
        private readonly ILuaFuncArgumentsReader requestReader;
        private readonly LuaStateAccessor stateAccessor;

        public sealed record Request([LuaFuncArgument(0)] GameCardId CardId);

        public GetTraitsFunction(ICardService cardService, ILuaFuncArgumentsReader requestReader, LuaStateAccessor stateAccessor)
        {
            this.cardService = cardService;
            this.requestReader = requestReader;
            this.stateAccessor = stateAccessor;
        }

        public Request Decode(LuaFuncArguments args) => requestReader.Read<Request>(args);

        public LuaValue Handle(Request request)
        {
            var state = stateAccessor.State ?? throw new InvalidOperationException("The Lua state is not initialized.");
            var table = state.CreateTable();
            var index = 1;
            foreach (var trait in cardService.GetTraits(request.CardId))
            {
                table[index++] = LuaValue.FromNumber((ushort) trait);
            }

            return table;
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
