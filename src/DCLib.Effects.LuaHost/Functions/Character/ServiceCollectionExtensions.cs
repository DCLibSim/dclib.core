namespace DCLib.Effects.LuaHost.Functions.Character;

using Actions;
using Conditions;
using Microsoft.Extensions.DependencyInjection;
using Properties;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaCharacterFunctions(this IServiceCollection services)
    {
        services.AddScoped<GetController>();
        services.AddScoped<IsColourFunction>();
        services.AddScoped<IsLevelFunction>();
        services.AddScoped<IsLevelOrLowerFunction>();
        services.AddScoped<IsNameFunction>();
        services.AddScoped<GetTopCardFunction>();
        services.AddScoped<AddToDigivolutionCardFunction>();
        services.AddScoped<GetDigivolutionCardsFunction>();
        services.AddScoped<GetDpFunction>();
        services.AddScoped<IsSuspendedFunction>();
        services.AddScoped<CanDeclareAttackFunction>();
        services.AddScoped<CanAttackPlayerFunction>();
        services.AddScoped<CanAttackTargetFunction>();
        services.AddScoped<IsTamerFunction>();
        services.AddScoped<IsDigimonFunction>();
        services.AddScoped<DigivolveFunction>();
        services.AddScoped<LinkFunction>();
        services.AddScoped<LinkCharacterFunction>();
        services.AddScoped<IsCharacterTraitFunction>();
        services.AddScoped<IsRemovedFunction>();
        services.AddScoped<GetLinkedCardsFunction>();
        services.AddScoped<GetMaximumLinksFunction>();
        services.AddScoped<MergeFunction>();
        return services;
    }
}
