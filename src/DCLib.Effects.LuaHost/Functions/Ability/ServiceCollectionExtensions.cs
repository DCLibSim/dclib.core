namespace DCLib.Effects.LuaHost.Functions.Ability;

using Actions;
using Conditions;
using Properties;
using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaAbilityFunctions(this IServiceCollection services)
    {
        services.AddScoped<CreateAbilityFunction>();
        services.AddScoped<RegisterAbilityFunction>();
        services.AddScoped<GetCountLimitFunction>();
        services.AddScoped<GetDescriptionFunction>();
        services.AddScoped<GetEffectFunction>();
        services.AddScoped<GetEffectIconFunction>();
        services.AddScoped<GetHandlerFunction>();
        services.AddScoped<GetHandlerPlayerFunction>();
        services.AddScoped<GetKeywordFunction>();
        services.AddScoped<GetKeywordActionFunction>();
        services.AddScoped<GetLabelFunction>();
        services.AddScoped<GetLocationFunction>();
        services.AddScoped<GetModifierFunction>();
        services.AddScoped<GetOriginalSourceFunction>();
        services.AddScoped<GetPropertiesFunction>();
        services.AddScoped<GetReasonModifierFunction>();
        services.AddScoped<GetResetFunction>();
        services.AddScoped<GetResetCountdownFunction>();
        services.AddScoped<GetSourceFunction>();
        services.AddScoped<GetSourceArchetypesFunction>();
        services.AddScoped<GetSourceCardTypesFunction>();
        services.AddScoped<GetSourceColourFunction>();
        services.AddScoped<GetSourceDpFunction>();
        services.AddScoped<GetSourceLevelFunction>();
        services.AddScoped<GetSourceNamesFunction>();
        services.AddScoped<GetSourceTraitsFunction>();
        services.AddScoped<GetTargetRangeFunction>();
        services.AddScoped<GetTimingFunction>();
        services.AddScoped<GetTriggerFunction>();
        services.AddScoped<GetTypeFunction>();
        services.AddScoped<SetActivationFunction>();
        services.AddScoped<SetConditionFunction>();
        services.AddScoped<SetCountLimitFunction>();
        services.AddScoped<SetDescriptionFunction>();
        services.AddScoped<SetEffectFunction>();
        services.AddScoped<SetEffectIconFunction>();
        services.AddScoped<SetKeywordFunction>();
        services.AddScoped<SetKeywordActionFunction>();
        services.AddScoped<SetLabelFunction>();
        services.AddScoped<SetLocationFunction>();
        services.AddScoped<SetMandatoryWhenFunction>();
        services.AddScoped<SetModifierFunction>();
        services.AddScoped<SetOperationFunction>();
        services.AddScoped<SetPropertiesFunction>();
        services.AddScoped<SetReasonModifierFunction>();
        services.AddScoped<SetResetFunction>();
        services.AddScoped<SetTargetFunction>();
        services.AddScoped<SetTargetRangeFunction>();
        services.AddScoped<SetTimingFunction>();
        services.AddScoped<SetTriggerFunction>();
        services.AddScoped<SetTypeFunction>();
        services.AddScoped<SetValueFunction>();
        services.AddScoped<IsKeywordFunction>();
        services.AddScoped<HasKeywordActionFunction>();
        services.AddScoped<HasTimingFunction>();
        return services;
    }
}