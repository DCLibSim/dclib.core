namespace DCLib.Effects.LuaHost.Functions.Handler;

using Abilities;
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
            .CreateFunction<GetFlag, GetFlag.Request>("GetFlag")
            .CreateFunction<RegisterAbility, RegisterAbility.Request>("RegisterAbility")
            .CreateFunction<HasKeywordFunction, HasKeywordFunction.Request>("HasKeyword")
            .CreateFunction<GetAbilitiesWithKeywordFunction, GetAbilitiesWithKeywordFunction.Request>("GetAbilitiesWithKeyword")
            .CreateFunction<GetAbilitiesWithKeywordActionFunction, GetAbilitiesWithKeywordActionFunction.Request>("GetAbilitiesWithKeywordAction")
            .CreateFunction<GetAbilitiesWithTimingFunction, GetAbilitiesWithTimingFunction.Request>("GetAbilitiesWithTiming");
        return builder;
    }
}