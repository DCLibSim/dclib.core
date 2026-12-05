namespace DCLib.Effects.LuaHost.Functions.Character;

using Actions;
using Conditions;
using Fields;
using Properties;
using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaCharacterFunctions(this IServiceCollection services)
    {
        services.AddScoped<GetController>();
        services.AddScoped<IsColourFunction>();
        services.AddScoped<IsLevelFunction>();
        services.AddScoped<IsNameFunction>();
        services.AddScoped<GetTopCardFunction>();
        services.AddScoped<AddToDigivolutionCardFunction>();
        services.AddScoped<GetDigivolutionCardsFunction>();
        services.AddScoped<GetDpFunction>();
        services.AddScoped<IsSuspendedFunction>();
        services.AddScoped<IsTamerFunction>();
        services.AddScoped<DigivolveFunction>();
        services.AddScoped<MergeFunction>();
        services.AddScoped<RegisterFlagFunction>();
        services.AddScoped<GetFlagFunction>();
        return services;
    }
}
