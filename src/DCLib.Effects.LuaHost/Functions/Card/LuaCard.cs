namespace DCLib.Effects.LuaHost.Functions.Card;

using Converters.ParameterConverters;
using Converters.TypeConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Data.Types;
using DCLib.Effects.LuaHost.Builder;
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
            .CreateFunction<GetDpFunction, GetDpFunction.Request>("GetDP");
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
}
