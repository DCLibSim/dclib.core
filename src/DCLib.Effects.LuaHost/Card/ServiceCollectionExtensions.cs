namespace DCLib.Effects.LuaHost.Card;

using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public  static IServiceCollection AddLuaCardFunctions(this IServiceCollection services)
    {
        services.AddScoped<LuaCard.DefineCardFunction>();
        return services;
    }
}