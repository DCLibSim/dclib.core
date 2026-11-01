namespace DCLib.Effects.LuaHost.ServiceCollectionExtensions;

using Ability;
using Builder;
using Card;
using Character;
using Converters;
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