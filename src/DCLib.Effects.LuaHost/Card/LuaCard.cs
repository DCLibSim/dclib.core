namespace DCLib.Effects.LuaHost.Card;

using Ability;
using Builder;
using Exceptions;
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

        public record Request(string CardNumber, LuaFunction CardInitFunction);

        public DefineCardFunction(CardScriptRegistry cardScriptRegistry)
        {
            this.cardScriptRegistry = cardScriptRegistry;
        }

        public Request Decode(LuaFuncArguments args)
        {
            if (args[0].Type is not LuaValueType.String ||
                args[1].Type is not LuaValueType.Function)
            {
                throw new InvalidLuaDataTypeException<Request>(args[0]);
            }

            return new Request(args[0].Read<string>(), args[1].Read<LuaFunction>());
        }

        public LuaValue Handle(Request request)
        {
            cardScriptRegistry.Register(request.CardNumber, request.CardInitFunction);
            return LuaValue.Nil;
        }
    }
}
