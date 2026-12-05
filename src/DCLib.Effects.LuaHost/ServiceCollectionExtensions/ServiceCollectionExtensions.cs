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

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDcLibLuaHost(this IServiceCollection services)
    {
        services.TryAddScoped<DcLibScriptRuntime>();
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