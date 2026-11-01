namespace DCLib.Effects.LuaHost.Character;

using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaCharacterFunctions(this IServiceCollection services)
    {
        services.AddScoped<LuaCharacter.IsColourFunction>();
        services.AddScoped<LuaCharacter.IsLevelFunction>();
        return services;
    }
}
