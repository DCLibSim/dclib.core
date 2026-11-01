namespace DCLib.Effects.LuaHost.Converters;

using Card;
using Core.Rules.Abstractions.Delegates;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NuLua;
using ParameterConverters;
using TypeConverters;
using TypeConverters.LuaUserData;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaConverters(this IServiceCollection services)
    {
        services.TryAddSingleton<LuaStateAccessor>();
        services.TryAddSingleton<CardScriptRegistry>();
        services.TryAddScoped<ILuaState>(serviceProvider =>
            serviceProvider.GetRequiredService<LuaStateAccessor>().State
            ?? throw new InvalidOperationException("The Lua state has not been built."));
        services.TryAddScoped<LuaIdFactory>();
        services.TryAddScoped<ILuaConverter<int>, LuaIntConverter>();
        services.TryAddScoped<ILuaConverter<string>, LuaStringConverter>();
        services.TryAddScoped<ILuaConverter<LuaFunction>, LuaFunctionConverter>();
        services.TryAddScoped<ILuaFuncArgumentsReader, LuaFuncArgumentsReader>();
        services.TryAddScoped<LuaGameCardIdConverter>();
        services.TryAddScoped<LuaGameCharacterIdConverter>();
        services.TryAddScoped<LuaAbilityIdConverter>();
        services.TryAddScoped<ILuaConverter<GameCardId>>(serviceProvider =>
            new LuaIdConverterDecorator<GameCardId>(
                serviceProvider.GetRequiredService<LuaGameCardIdConverter>(),
                LuaIdKind.Card,
                serviceProvider.GetRequiredService<LuaIdFactory>()));
        services.TryAddScoped<ILuaConverter<GameCharacterId>>(serviceProvider =>
            new LuaIdConverterDecorator<GameCharacterId>(
                serviceProvider.GetRequiredService<LuaGameCharacterIdConverter>(),
                LuaIdKind.Character,
                serviceProvider.GetRequiredService<LuaIdFactory>()));
        services.TryAddScoped<ILuaConverter<AbilityId>>(serviceProvider =>
            new LuaIdConverterDecorator<AbilityId>(
                serviceProvider.GetRequiredService<LuaAbilityIdConverter>(),
                LuaIdKind.Ability,
                serviceProvider.GetRequiredService<LuaIdFactory>()));
        services.TryAddScoped<ILuaConverter<AbilityHandler>, LuaAbilityHandlerConverter>();
        services.TryAddScoped<ILuaConverter<ValueFunc>, LuaValueFuncConverter>();
        services.TryAddScoped<ILuaConverter<TargetFunc>, LuaTargetFuncConverter>();
        return services;
    }
}