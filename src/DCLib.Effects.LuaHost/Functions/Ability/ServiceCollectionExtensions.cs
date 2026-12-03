namespace DCLib.Effects.LuaHost.Functions.Ability;

using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaAbilityFunctions(this IServiceCollection services)
    {
        services.AddScoped<LuaAbility.RegisterAbilityFunction>();
        services.AddScoped<LuaAbility.GetHandlerFunction>();
        services.AddScoped<LuaAbility.GetPropertiesFunction>();
        services.AddScoped<LuaAbility.GetTriggerFunction>();
        services.AddScoped<LuaAbility.IsKeywordFunction>();
        services.AddScoped<LuaAbility.HasKeywordActionFunction>();
        services.AddScoped<LuaAbility.HasTimingFunction>();
        return services;
    }
}