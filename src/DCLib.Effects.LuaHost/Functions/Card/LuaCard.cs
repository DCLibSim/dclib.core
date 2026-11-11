namespace DCLib.Effects.LuaHost.Functions.Card;

using Converters.ParameterConverters;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CardService;
using DCLib.Effects.LuaHost.Builder;
using NuLua;

internal static class LuaCard
{
    public static LuaStateBuilder<TState> RegisterCardTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Card")
            .CreateFunction<IsName, IsName.Request>("IsName");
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
}
