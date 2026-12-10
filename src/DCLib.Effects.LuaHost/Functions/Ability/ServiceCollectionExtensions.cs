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
        services.AddScoped<GetHandlerFunction>();
        services.AddScoped<GetHandlerPlayerFunction>();
        services.AddScoped<GetLabelObjectFunction>();
        services.AddScoped<GetSourceArchetypesFunction>();
        services.AddScoped<GetSourceCardTypesFunction>();
        services.AddScoped<GetSourceColourFunction>();
        services.AddScoped<GetSourceDpFunction>();
        services.AddScoped<GetSourceLevelFunction>();
        services.AddScoped<GetSourceNamesFunction>();
        services.AddScoped<GetSourceTraitsFunction>();
        services.AddScoped<SetLabelObjectFunction>();
        services.AddScoped<IsKeywordFunction>();
        services.AddScoped<HasKeywordActionFunction>();
        services.AddScoped<HasTimingFunction>();
        return services;
    }
}