namespace DCLib.Effects.LuaHost.Functions.Ability;

using DCLib.Effects.LuaHost.Builder;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Ability.Actions;
using DCLib.Effects.LuaHost.Functions.Ability.Conditions;
using DCLib.Effects.LuaHost.Functions.Ability.Properties;

internal static class LuaAbility
{
    public static LuaStateBuilder<TState> RegisterAbilityTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Ability")
            .CreateFunction<CreateAbilityFunction, CreateAbilityFunction.CreateAbilityTable>("Register")
            .CreateFunction<RegisterAbilityFunction, RegisterAbilityFunction.RegisterAbilityTable>("Register")
            .CreateFunction<GetHandlerFunction, GetHandlerFunction.Request>("GetHandler")
            .CreateFunction<GetHandlerPlayerFunction, GetHandlerPlayerFunction.Request>("GetHandlerPlayer")
            .CreateFunction<GetLabelObjectFunction, GetLabelObjectFunction.Request>("GetLabelObject")
            .CreateFunction<GetSourceArchetypesFunction, GetSourceArchetypesFunction.Request>("GetSourceArchetypes")
            .CreateFunction<GetSourceCardTypesFunction, GetSourceCardTypesFunction.Request>("GetSourceCardTypes")
            .CreateFunction<GetSourceColourFunction, GetSourceColourFunction.Request>("GetSourceColour")
            .CreateFunction<GetSourceDpFunction, GetSourceDpFunction.Request>("GetSourceDp")
            .CreateFunction<GetSourceLevelFunction, GetSourceLevelFunction.Request>("GetSourceLevel")
            .CreateFunction<GetSourceNamesFunction, GetSourceNamesFunction.Request>("GetSourceNames")
            .CreateFunction<GetSourceTraitsFunction, GetSourceTraitsFunction.Request>("GetSourceTraits")
            .CreateFunction<SetLabelObjectFunction, SetLabelObjectFunction.Request>("SetLabelObject")
            .CreateFunction<IsKeywordFunction, IsKeywordFunction.Request>("IsKeyword")
            .CreateFunction<HasKeywordActionFunction, HasKeywordActionFunction.Request>("HasKeywordAction")
            .CreateFunction<HasTimingFunction, HasTimingFunction.Request>("HasTiming");
        return builder;
    }
}
