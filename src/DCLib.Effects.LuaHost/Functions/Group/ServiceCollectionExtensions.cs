namespace DCLib.Effects.LuaHost.Functions.Group;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NuLua;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaGroupFunctions(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped(serviceProvider => new LuaGroup<GameCardId>(
            serviceProvider.GetRequiredService<ILuaState>(),
            serviceProvider.GetRequiredService<ILuaConverter<GameCardId>>(),
            serviceProvider.GetRequiredService<ILuaConverter<int>>(),
            serviceProvider.GetRequiredService<ILuaConverter<string>>(),
            "CardGroup"));
        services.TryAddScoped(serviceProvider => new LuaGroup<GameCharacterId>(
            serviceProvider.GetRequiredService<ILuaState>(),
            serviceProvider.GetRequiredService<ILuaConverter<GameCharacterId>>(),
            serviceProvider.GetRequiredService<ILuaConverter<int>>(),
            serviceProvider.GetRequiredService<ILuaConverter<string>>(),
            "CharacterGroup"));
        services.TryAddScoped(serviceProvider => new LuaGroup<AbilityId>(
            serviceProvider.GetRequiredService<ILuaState>(),
            serviceProvider.GetRequiredService<ILuaConverter<AbilityId>>(),
            serviceProvider.GetRequiredService<ILuaConverter<int>>(),
            serviceProvider.GetRequiredService<ILuaConverter<string>>(),
            "AbilityGroup"));
        return services;
    }
}
