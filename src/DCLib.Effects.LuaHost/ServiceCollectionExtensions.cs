namespace DCLib.Effects.LuaHost;

using Converters;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers services required by LuaHost script converters.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the converters used to map Lua values into DCLib values.
    /// </summary>
    /// <param name="services">The service collection to add the converters to.</param>
    /// <returns>The service collection with LuaHost converters registered.</returns>
    public static IServiceCollection AddLuaHostConverters(this IServiceCollection services)
    {
        services.AddSingleton<LuaValueWriter>();
        services.AddSingleton<LuaAbilityConverters>();
        services.AddSingleton<LuaAbilityIdConverter>();
        services.AddSingleton<LuaAbilityHandlerConverter>();
        services.AddSingleton<LuaAbilityTypeConverter>();
        services.AddSingleton<LuaIntConverter>();
        services.AddSingleton<LuaValuePassthroughConverter>();
        return services;
    }
}
