namespace DCLib.Core.Services.ServiceCollectionExtensions;

using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.CardService;
using DCLib.Core.Services.GameStateService;
using DCLib.Core.Services.PlayerActionService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// A set of extension methods for related to registering game services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the game state repositories for use with <see cref="PuzzleHandler"/>.
    /// </summary>
    /// <param name="serviceBuilder">The service collection to register the repositories to.</param>
    /// <returns><paramref name="serviceBuilder"/>.</returns>
    public static IServiceCollection RegisterGameServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<AbilityService>();
        serviceBuilder.TryAddScoped<IAbilityService>(sp => sp.GetRequiredService<AbilityService>());
        serviceBuilder.TryAddScoped<IAbilityStackService>(sp => sp.GetRequiredService<AbilityService>());
        serviceBuilder.TryAddScoped<ICardService, CardService>();
        serviceBuilder.TryAddScoped<GameStateService>();
        serviceBuilder.TryAddScoped<PlayerActionService>();
        return serviceBuilder;
    }
}
