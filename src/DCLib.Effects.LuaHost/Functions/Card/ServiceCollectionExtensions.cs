namespace DCLib.Effects.LuaHost.Functions.Card;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public  static IServiceCollection AddLuaCardFunctions(this IServiceCollection services)
    {
        services.TryAddScoped<CardScriptRegistry>();
        services.TryAddScoped<LuaCard.IsName>();
        services.TryAddScoped<LuaCard.IsColourFunction>();
        services.TryAddScoped<LuaCard.IsLevelFunction>();
        services.TryAddScoped<LuaCard.GetControllerFunction>();
        services.TryAddScoped<LuaCard.GetDpFunction>();
        services.TryAddScoped<LuaCard.GetLevelFunction>();
        services.TryAddScoped<LuaCard.GetTraitsFunction>();
        services.TryAddScoped<LuaCard.GetPlayCostFunction>();
        services.TryAddScoped<LuaCard.RegisterFlagFunction>();
        services.TryAddScoped<LuaCard.GetFlagFunction>();
        return services;
    }
}
