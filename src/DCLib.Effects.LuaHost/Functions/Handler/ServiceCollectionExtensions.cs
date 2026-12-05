namespace DCLib.Effects.LuaHost.Functions.Handler;

using Flags;
using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaHandlerFunctions(this IServiceCollection services)
    {
        services.AddScoped<GetFlag>();
        services.AddScoped<RegisterFlag>();
        return services;
    }
}
