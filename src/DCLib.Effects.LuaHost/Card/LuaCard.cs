namespace DCLib.Effects.LuaHost.Card;

using Builder;
using Converters.ParameterConverters;
using NuLua;

internal static class LuaCard
{
    public static LuaStateBuilder<TState> RegisterCardTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Card")
            .CreateFunction<DefineCardFunction, DefineCardFunction.Request>("Define");
        return builder;
    }

    public sealed class DefineCardFunction : ILuaFunction<DefineCardFunction.Request>
    {
        private readonly CardScriptRegistry cardScriptRegistry;
        private readonly ILuaFuncArgumentsReader argumentsReader;

        public record Request(
            [LuaFuncArgument(0)] string CardNumber,
            [LuaFuncArgument(1)] LuaFunction CardInitFunction);

        public DefineCardFunction(
            CardScriptRegistry cardScriptRegistry,
            ILuaFuncArgumentsReader argumentsReader)
        {
            this.cardScriptRegistry = cardScriptRegistry;
            this.argumentsReader = argumentsReader;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request)
        {
            cardScriptRegistry.Register(request.CardNumber, request.CardInitFunction);
            return LuaValue.Nil;
        }
    }
}
