namespace DCLib.Effects.LuaHost.Functions.Card;

using Actions;
using Conditions;
using Fields;
using Properties;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public  static IServiceCollection AddLuaCardFunctions(this IServiceCollection services)
    {
        services.TryAddScoped<CardScriptRegistry>();
        services.TryAddScoped<IsName>();
        services.TryAddScoped<IsColourFunction>();
        services.TryAddScoped<IsLevelFunction>();
        services.TryAddScoped<GetControllerFunction>();
        services.TryAddScoped<GetDpFunction>();
        services.TryAddScoped<GetLevelFunction>();
        services.TryAddScoped<IsTraitFunction>();
        services.TryAddScoped<GetPlayCostFunction>();
        services.TryAddScoped<RegisterFlagFunction>();
        services.TryAddScoped<GetFlagFunction>();
        return services;
    }
}
