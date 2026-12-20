namespace DCLib.Effects.LuaHost.Functions.Card;

using Character;
using DCLib.Effects.LuaHost.Builder;
using NuLua;
using DCLib.Effects.LuaHost.Converters.TypeConverters.LuaUserData;
using DCLib.Effects.LuaHost.Functions.Card.Conditions;
using DCLib.Effects.LuaHost.Functions.Card.Properties;
using Handler;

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
            .CreateFunction<IsLevelOrLowerFunction, IsLevelOrLowerFunction.Request>("IsLevelOrLower")
            .CreateFunction<GetControllerFunction, GetControllerFunction.Request>("GetController")
            .CreateFunction<GetDpFunction, GetDpFunction.Request>("GetDP")
            .CreateFunction<GetLevelFunction, GetLevelFunction.Request>("GetLevel")
            .CreateFunction<IsTraitFunction, IsTraitFunction.Request>("IsTrait")
            .CreateFunction<GetPlayCostFunction, GetPlayCostFunction.Request>("GetPlayCost")
            .CreateFunction<GetOptionColourFunction, GetOptionColourFunction.Request>("GetOptionColour")
            .CreateFunction<GetSetIdFunction, GetSetIdFunction.Request>("GetSetId")
            .CreateFunction<GetUseCostFunction, GetUseCostFunction.Request>("GetUseCost")
            .CreateFunction("Is", args => LuaCharacter.IsKind(args, LuaIdKind.Card))
            .RegisterHandlerFunctions();
        return builder;
    }
}
