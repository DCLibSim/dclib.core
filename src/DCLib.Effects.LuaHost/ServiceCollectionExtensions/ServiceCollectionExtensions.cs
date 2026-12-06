namespace DCLib.Effects.LuaHost.ServiceCollectionExtensions;

using Builder;
using Converters;
using Functions.Ability;
using Functions.Card;
using Functions.Character;
using Functions.Game;
using Functions.Group;
using Functions.Handler;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NuLua;

/// <summary>
/// Dependency injection registration for the DCLib Lua host.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the DCLib Lua host: the script runtime (resolved as <see cref="ILuaInterpreter"/>, one per scope), the Lua state accessor, the Lua function tables (Ability, Card, Character,
    /// Game, Group and Handler) and the converters between Lua values and DCLib types.
    /// </summary>
    /// <param name="services">The service collection to add the Lua host to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddDcLibLuaHost(this IServiceCollection services)
    {
        services.TryAddScoped<DcLibScriptRuntime>();
        services.TryAddScoped<ILuaInterpreter, DcLibScriptRuntime>();
        services.AddLuaStateAccessor();
        services.AddLuaAbilityFunctions();
        services.AddLuaCardFunctions();
        services.AddLuaCharacterFunctions();
        services.AddLuaGameFunctions();
        services.AddLuaGroupFunctions();
        services.AddLuaHandlerFunctions();
        services.AddLuaConverters();

        return services;
    }
    
    private static IServiceCollection AddLuaStateAccessor(this IServiceCollection services)
    {
        services.TryAddScoped<LuaStateAccessor>();
        services.TryAddScoped<ILuaState>(serviceProvider =>
            serviceProvider.GetRequiredService<LuaStateAccessor>().State
            ?? throw new InvalidOperationException("The Lua state has not been built."));
        return services;
    }
}