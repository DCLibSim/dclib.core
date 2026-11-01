namespace DCLib.Effects.LuaHost.Converters;

using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaAbilityConverters(this IServiceCollection services)
    {
        services.TryAddScoped<IConverter<int>, LuaIntConverter>();
        services.TryAddScoped<IConverter<GameCardId>, LuaGameCardIdConverter>();
        services.TryAddScoped<IConverter<GameCharacterId>, LuaGameCharacterIdConverter>();
        services.TryAddScoped<IConverter<AbilityHandler>, LuaAbilityHandlerConverter>();
        return services;
    }
}