namespace DCLib.Effects.LuaHost.Functions.Card;

using DCLib.Effects.LuaHost.Builder;
using Flags;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Card.Actions;
using DCLib.Effects.LuaHost.Functions.Card.Conditions;
using DCLib.Effects.LuaHost.Functions.Card.Fields;
using DCLib.Effects.LuaHost.Functions.Card.Properties;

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
}
