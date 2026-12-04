namespace DCLib.Effects.LuaHost.Functions.Game;

using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaGameFunctions(this IServiceCollection services)
    {
        services.AddScoped<LuaGame.GetMatchingCharactersFunction>();
        services.AddScoped<LuaGame.GetMatchingCardsFunction>();
        services.AddScoped<LuaGame.GetAbilitiesForHandlerWithKeywordFunction>();
        services.AddScoped<LuaGame.GetAbilitiesForHandlerWithKeywordActionFunction>();
        services.AddScoped<LuaGame.GetAbilitiesForHandlerWithTimingFunction>();
        services.AddScoped<LuaGame.IsHasAbilitiesWithKeywordActionFunction>();
        services.AddScoped<LuaGame.IsExistingMatchingCharacterFunction>();
        services.AddScoped<LuaGame.PreventDeletionFunction>();
        services.AddScoped<LuaGame.CanPayCostFunction>();
        services.AddScoped<LuaGame.GetMemoryFunction>();
        services.AddScoped<LuaGame.GetReducedPaidCostFunction>();
        services.AddScoped<LuaGame.ReducePaidCostFunction>();
        services.AddScoped<LuaGame.SuspendFunction>();
        services.AddScoped<LuaGame.SelectMatchingCharacterFunction>();
        services.AddScoped<LuaGame.SelectCardsFunction>();
        services.AddScoped<LuaGame.SelectMatchingCardFunction>();
        services.AddScoped<LuaGame.DeleteFunction>();
        services.AddScoped<LuaGame.AddSecurityFunction>();
        services.AddScoped<LuaGame.LoadScriptFunction>();
        services.AddScoped<LuaGame.DrawCardsFunction>();
        services.AddScoped<LuaGame.RevealCardsFunction>();
        services.AddScoped<LuaGame.UnrevealCardsFunction>();
        services.AddScoped<LuaGame.CreateCharacterFunction>();
        services.AddScoped<LuaGame.PerformProcedureFunction>();
        services.AddScoped<LuaGame.DnaDigivolveFunction>();
        services.AddScoped<LuaGame.RaiseEventFunction>();
        services.AddScoped<LuaGame.RegisterFlagFunction>();
        services.AddScoped<LuaGame.GetFlagFunction>();
        return services;
    }
}
