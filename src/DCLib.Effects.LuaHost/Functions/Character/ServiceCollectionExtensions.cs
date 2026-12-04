namespace DCLib.Effects.LuaHost.Functions.Character;

using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaCharacterFunctions(this IServiceCollection services)
    {
        services.AddScoped<LuaCharacter.GetController>();
        services.AddScoped<LuaCharacter.IsColourFunction>();
        services.AddScoped<LuaCharacter.IsLevelFunction>();
        services.AddScoped<LuaCharacter.IsNameFunction>();
        services.AddScoped<LuaCharacter.GetTopCardFunction>();
        services.AddScoped<LuaCharacter.AddToDigivolutionCardFunction>();
        services.AddScoped<LuaCharacter.GetDigivolutionCardsFunction>();
        services.AddScoped<LuaCharacter.GetDpFunction>();
        services.AddScoped<LuaCharacter.IsSuspendedFunction>();
        services.AddScoped<LuaCharacter.IsTamerFunction>();
        services.AddScoped<LuaCharacter.DigivolveFunction>();
        services.AddScoped<LuaCharacter.MergeFunction>();
        services.AddScoped<LuaCharacter.RegisterFlagFunction>();
        services.AddScoped<LuaCharacter.GetFlagFunction>();
        return services;
    }
}
