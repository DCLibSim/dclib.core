namespace DCLib.Effects.LuaHost.Converters;

using Core.Rules.Abstractions.Delegates;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaAbilityConverters(this IServiceCollection services)
    {
        services.TryAddScoped<ILuaConverter<int>, LuaIntConverter>();
        services.TryAddScoped<ILuaConverter<GameCardId>, LuaGameCardIdConverter>();
        services.TryAddScoped<ILuaConverter<GameCharacterId>, LuaGameCharacterIdConverter>();
        services.TryAddScoped<ILuaConverter<AbilityId>, LuaAbilityIdConverter>();
        services.TryAddScoped<ILuaConverter<AbilityHandler>, LuaAbilityHandlerConverter>();
        services.TryAddScoped<ILuaConverter<ValueFunc>, LuaValueFuncConverter>();
        return services;
    }
}