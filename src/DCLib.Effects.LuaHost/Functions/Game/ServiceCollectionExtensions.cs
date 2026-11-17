namespace DCLib.Effects.LuaHost.Functions.Game;

using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaGameFunctions(this IServiceCollection services)
    {
        services.AddScoped<LuaGame.GetMatchingCharactersFunction>();
        services.AddScoped<LuaGame.GetMatchingCardsFunction>();
        services.AddScoped<LuaGame.GetAbilitiesForCharacterWithKeywordFunction>();
        services.AddScoped<LuaGame.GetAbilitiesForCharacterWithKeywordActionFunction>();
        services.AddScoped<LuaGame.GetAbilitiesForCharacterWithTimingFunction>();
        services.AddScoped<LuaGame.IsExistingMatchingCharacterFunction>();
        services.AddScoped<LuaGame.PreventDeletionFunction>();
        services.AddScoped<LuaGame.SelectMatchingCharacterFunction>();
        services.AddScoped<LuaGame.SelectMatchingCardFunction>();
        services.AddScoped<LuaGame.DeleteFunction>();
        services.AddScoped<LuaGame.AddSecurityFunction>();
        return services;
    }
}
