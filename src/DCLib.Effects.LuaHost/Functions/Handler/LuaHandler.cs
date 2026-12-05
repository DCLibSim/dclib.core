namespace DCLib.Effects.LuaHost.Functions.Handler;

using DCLib.Effects.LuaHost.Builder;
using Flags;
using NuLua;

internal static class LuaHandler
{
    public static LuaTableBuilder<TState> RegisterHandlerFunctions<TState>(this LuaTableBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateFunction<RegisterFlag, RegisterFlag.Request>("RegisterFlag")
            .CreateFunction<GetFlag, GetFlag.Request>("GetFlag");
        return builder;
    }
}