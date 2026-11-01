namespace DCLib.Effects.LuaHost.Card;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public  static IServiceCollection AddLuaCardFunctions(this IServiceCollection services)
    {
        services.TryAddScoped<CardScriptRegistry>();
        services.AddScoped<LuaCard.DefineCardFunction>();
        return services;
    }
}