namespace DCLib.Effects.LuaHost.Functions.Ability;

using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaAbilityFunctions(this IServiceCollection services)
    {
        services.AddScoped<LuaAbility.RegisterAbilityFunction>();
        services.AddScoped<LuaAbility.GetHandlerFunction>();
        services.AddScoped<LuaAbility.GetHandlerPlayerFunction>();
        services.AddScoped<LuaAbility.GetSourceArchetypesFunction>();
        services.AddScoped<LuaAbility.GetSourceCardTypesFunction>();
        services.AddScoped<LuaAbility.GetSourceColourFunction>();
        services.AddScoped<LuaAbility.GetSourceDpFunction>();
        services.AddScoped<LuaAbility.GetSourceLevelFunction>();
        services.AddScoped<LuaAbility.GetSourceNamesFunction>();
        services.AddScoped<LuaAbility.GetSourceTraitsFunction>();
        services.AddScoped<LuaAbility.IsKeywordFunction>();
        services.AddScoped<LuaAbility.HasKeywordActionFunction>();
        services.AddScoped<LuaAbility.HasTimingFunction>();
        return services;
    }
}