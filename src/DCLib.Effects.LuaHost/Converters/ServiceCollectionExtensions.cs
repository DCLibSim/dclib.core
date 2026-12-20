namespace DCLib.Effects.LuaHost.Converters;

using Core.Rules.Abstractions.Delegates;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService.Models;
using Core.Rules.Abstractions.Types;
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
        services.AddLuaParameterReader();
        services.AddLuaTypeConverters();
        return services;
    }
    
    private static IServiceCollection AddLuaTypeConverters(this IServiceCollection services)
    {
        services.TryAddScoped<LuaIdFactory>();
        services.TryAddScoped<ILuaConverter<int>, LuaIntConverter>();
        services.TryAddScoped<ILuaConverter<long>, LuaLongConverter>();
        services.TryAddScoped<ILuaConverter<string>, LuaStringConverter>();
        services.TryAddScoped<ILuaConverter<LuaFunction>, LuaFunctionConverter>();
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
        services.TryAddScoped<ILuaConverter<IReadOnlyList<GameCardId>>, LuaGroupConverter<GameCardId>>();
        services.TryAddScoped<ILuaConverter<IReadOnlyList<GameCharacterId>>, LuaGroupConverter<GameCharacterId>>();
        services.TryAddScoped<ILuaConverter<IReadOnlyList<AbilityId>>, LuaAbilityListConverter>();
        services.TryAddScoped<ILuaConverter<AbilityHandler>, LuaAbilityHandlerConverter>();
        services.TryAddScoped<ILuaConverter<LabelObject>, LuaLabelObjectConverter>();
        services.TryAddScoped<ILuaConverter<ConditionFunc>, LuaConditionFuncConverter>();
        services.TryAddScoped<ILuaConverter<OperationFunc>, LuaOperationFuncConverter>();
        services.TryAddScoped<ILuaConverter<ValueFunc>, LuaValueFuncConverter>();
        services.TryAddScoped<ILuaConverter<TargetFunc>, LuaTargetFuncConverter>();
        services.TryAddScoped<ILuaConverter<TargetRange>, LuaTargetRangeConverter>();
        services.TryAddScoped<ILuaConverter<StringIdentifier>, LuaStringIdentifierConverter>();
        services.TryAddScoped<ILuaConverter<ActivationCountLimit>, LuaActivationCountLimitConverter>();
        return services;
    }
    
    private static IServiceCollection AddLuaParameterReader(this IServiceCollection services)
    {
        services.TryAddScoped<ILuaFuncArgumentsReader, LuaFuncArgumentsReader>();
        return services;
    }
}