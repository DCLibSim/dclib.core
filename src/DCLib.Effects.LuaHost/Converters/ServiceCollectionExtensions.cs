namespace DCLib.Effects.LuaHost.Converters;

using Ability;
using Core.Rules.Abstractions.Delegates;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NuLua;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaConverters(this IServiceCollection services)
    {
        services.TryAddSingleton<LuaStateAccessor>();
        services.TryAddSingleton<CardScriptRegistry>();
        services.TryAddScoped<ILuaState>(serviceProvider =>
            serviceProvider.GetRequiredService<LuaStateAccessor>().State
            ?? throw new InvalidOperationException("The Lua state has not been built."));
        services.TryAddScoped<ILuaConverter<int>, LuaIntConverter>();
        services.TryAddScoped<ILuaConverter<GameCardId>, LuaGameCardIdConverter>();
        services.TryAddScoped<ILuaConverter<GameCharacterId>, LuaGameCharacterIdConverter>();
        services.TryAddScoped<ILuaConverter<AbilityId>, LuaAbilityIdConverter>();
        services.TryAddScoped<ILuaConverter<AbilityHandler>, LuaAbilityHandlerConverter>();
        services.TryAddScoped<ILuaConverter<ValueFunc>, LuaValueFuncConverter>();
        services.TryAddScoped<ILuaConverter<TargetFunc>, LuaTargetFuncConverter>();
        return services;
    }
}