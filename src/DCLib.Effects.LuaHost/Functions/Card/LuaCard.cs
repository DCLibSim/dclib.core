namespace DCLib.Effects.LuaHost.Functions.Card;

using DCLib.Effects.LuaHost.Builder;
using NuLua;

internal static class LuaCard
{
    public static LuaStateBuilder<TState> RegisterCardTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Card");
        return builder;
    }
}
