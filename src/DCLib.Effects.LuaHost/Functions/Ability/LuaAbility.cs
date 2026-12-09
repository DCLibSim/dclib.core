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
            .CreateFunction<CreateAbilityFunction, CreateAbilityFunction.CreateAbilityTable>("Create")
            .CreateFunction<RegisterAbilityFunction, RegisterAbilityFunction.RegisterAbilityTable>("Register")
            .CreateFunction<GetCountLimitFunction, GetCountLimitFunction.Request>("GetCountLimit")
            .CreateFunction<GetDescriptionFunction, GetDescriptionFunction.Request>("GetDescription")
            .CreateFunction<GetEffectFunction, GetEffectFunction.Request>("GetEffect")
            .CreateFunction<GetEffectIconFunction, GetEffectIconFunction.Request>("GetEffectIcon")
            .CreateFunction<GetHandlerFunction, GetHandlerFunction.Request>("GetHandler")
            .CreateFunction<GetHandlerPlayerFunction, GetHandlerPlayerFunction.Request>("GetHandlerPlayer")
            .CreateFunction<GetKeywordFunction, GetKeywordFunction.Request>("GetKeyword")
            .CreateFunction<GetKeywordActionFunction, GetKeywordActionFunction.Request>("GetKeywordAction")
            .CreateFunction<GetLabelFunction, GetLabelFunction.Request>("GetLabel")
            .CreateFunction<GetLocationFunction, GetLocationFunction.Request>("GetLocation")
            .CreateFunction<GetModifierFunction, GetModifierFunction.Request>("GetModifier")
            .CreateFunction<GetOriginalSourceFunction, GetOriginalSourceFunction.Request>("GetOriginalSource")
            .CreateFunction<GetPropertiesFunction, GetPropertiesFunction.Request>("GetProperties")
            .CreateFunction<GetReasonModifierFunction, GetReasonModifierFunction.Request>("GetReasonModifier")
            .CreateFunction<GetResetFunction, GetResetFunction.Request>("GetReset")
            .CreateFunction<GetResetCountdownFunction, GetResetCountdownFunction.Request>("GetResetCountdown")
            .CreateFunction<GetSourceFunction, GetSourceFunction.Request>("GetSource")
            .CreateFunction<GetSourceArchetypesFunction, GetSourceArchetypesFunction.Request>("GetSourceArchetypes")
            .CreateFunction<GetSourceCardTypesFunction, GetSourceCardTypesFunction.Request>("GetSourceCardTypes")
            .CreateFunction<GetSourceColourFunction, GetSourceColourFunction.Request>("GetSourceColour")
            .CreateFunction<GetSourceDpFunction, GetSourceDpFunction.Request>("GetSourceDp")
            .CreateFunction<GetSourceLevelFunction, GetSourceLevelFunction.Request>("GetSourceLevel")
            .CreateFunction<GetSourceNamesFunction, GetSourceNamesFunction.Request>("GetSourceNames")
            .CreateFunction<GetSourceTraitsFunction, GetSourceTraitsFunction.Request>("GetSourceTraits")
            .CreateFunction<GetTargetRangeFunction, GetTargetRangeFunction.Request>("GetTargetRange")
            .CreateFunction<GetTimingFunction, GetTimingFunction.Request>("GetTiming")
            .CreateFunction<GetTriggerFunction, GetTriggerFunction.Request>("GetTrigger")
            .CreateFunction<GetTypeFunction, GetTypeFunction.Request>("GetType")
            .CreateFunction<SetActivationFunction, SetActivationFunction.Request>("SetActivation")
            .CreateFunction<SetConditionFunction, SetConditionFunction.Request>("SetCondition")
            .CreateFunction<SetCountLimitFunction, SetCountLimitFunction.Request>("SetCountLimit")
            .CreateFunction<SetDescriptionFunction, SetDescriptionFunction.Request>("SetDescription")
            .CreateFunction<SetEffectFunction, SetEffectFunction.Request>("SetEffect")
            .CreateFunction<SetEffectIconFunction, SetEffectIconFunction.Request>("SetEffectIcon")
            .CreateFunction<SetKeywordFunction, SetKeywordFunction.Request>("SetKeyword")
            .CreateFunction<SetKeywordActionFunction, SetKeywordActionFunction.Request>("SetKeywordAction")
            .CreateFunction<SetLabelFunction, SetLabelFunction.Request>("SetLabel")
            .CreateFunction<SetLocationFunction, SetLocationFunction.Request>("SetLocation")
            .CreateFunction<SetMandatoryWhenFunction, SetMandatoryWhenFunction.Request>("SetMandatoryWhen")
            .CreateFunction<SetModifierFunction, SetModifierFunction.Request>("SetModifier")
            .CreateFunction<SetOperationFunction, SetOperationFunction.Request>("SetOperation")
            .CreateFunction<SetPropertiesFunction, SetPropertiesFunction.Request>("SetProperties")
            .CreateFunction<SetReasonModifierFunction, SetReasonModifierFunction.Request>("SetReasonModifier")
            .CreateFunction<SetResetFunction, SetResetFunction.Request>("SetReset")
            .CreateFunction<SetTargetFunction, SetTargetFunction.Request>("SetTarget")
            .CreateFunction<SetTargetRangeFunction, SetTargetRangeFunction.Request>("SetTargetRange")
            .CreateFunction<SetTimingFunction, SetTimingFunction.Request>("SetTiming")
            .CreateFunction<SetTriggerFunction, SetTriggerFunction.Request>("SetTrigger")
            .CreateFunction<SetTypeFunction, SetTypeFunction.Request>("SetType")
            .CreateFunction<SetValueFunction, SetValueFunction.Request>("SetValue")
            .CreateFunction<IsKeywordFunction, IsKeywordFunction.Request>("IsKeyword")
            .CreateFunction<HasKeywordActionFunction, HasKeywordActionFunction.Request>("HasKeywordAction")
            .CreateFunction<HasTimingFunction, HasTimingFunction.Request>("HasTiming");
        return builder;
    }
}
