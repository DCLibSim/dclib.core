namespace DCLib.Core.Services.ServiceCollectionExtensions;

using DCLib.Core.Repositories.AbilityRepository;
using DCLib.Core.Repositories.AbilityStackRepository;
using DCLib.Core.Repositories.GameCardRepository;
using DCLib.Core.Repositories.GameFieldRepository;
using DCLib.Core.Repositories.GameInstanceRepository;
using DCLib.Core.Repositories.GameStateRepository;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.GameMessageService;
using DCLib.Core.Services.GameStateService;
using DCLib.Core.Services.PlayerActionService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// 
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the game state repositories for use with <see cref="GameHandler"/>.
    /// </summary>
    /// <param name="serviceBuilder">The service collection to register the repositories to.</param>
    /// <returns><paramref name="serviceBuilder"/>.</returns>
    public static IServiceCollection RegisterGameServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<AbilityService>();
        serviceBuilder.TryAddScoped<GameStateService>();
        serviceBuilder.TryAddScoped<PlayerActionService>();
        return serviceBuilder;
    }
}
