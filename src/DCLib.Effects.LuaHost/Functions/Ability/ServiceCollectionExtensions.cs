namespace DCLib.Effects.LuaHost.Ability;

using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaAbilityFunctions(this IServiceCollection services)
    {
        services.AddScoped<LuaAbility.RegisterAbilityFunction>();
        return services;
    }
}