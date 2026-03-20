namespace DCLib.Core.Repositories.ServiceCollectionExtensions;

using DCLib.Core.Repositories.AbilityRepository;
using DCLib.Core.Repositories.AbilityStackRepository;
using DCLib.Core.Repositories.GameCardRepository;
using DCLib.Core.Repositories.GameFieldRepository;
using DCLib.Core.Repositories.GameInstanceRepository;
using DCLib.Core.Repositories.GameStateRepository;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// 
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the game state repositories for use with <see cref="PuzzleHandler"/>.
    /// </summary>
    /// <param name="serviceBuilder">The service collection to register the repositories to.</param>
    /// <returns><paramref name="serviceBuilder"/>.</returns>
    public static IServiceCollection RegisterGameRepositories(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IAbilityRepository, AbilityRepository>();
        serviceBuilder.TryAddScoped<IAbilityStackRepository, AbilityStackRepository>();
        serviceBuilder.TryAddScoped<IGameCardRepository, GameCardRepository>();
        serviceBuilder.TryAddScoped<IGameFieldRepository, GameFieldRepository>();
        serviceBuilder.TryAddScoped<IGameInstanceRepository, GameInstanceRepository>();
        serviceBuilder.TryAddScoped<IGameStateRepository, GameStateRepository>();
        return serviceBuilder;
    }
}
