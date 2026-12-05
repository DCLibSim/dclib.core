namespace DCLib.Core.Rules.Repositories;

using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.AbilityStackRepository;
using DCLib.Core.Rules.Repositories.EffectFlagRepository;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateChangeTracker;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using GameHandlers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// A set of extension methods for related to registering game repositories.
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
        serviceBuilder.TryAddScoped<IGameStateChangeTracker, GameStateChangeTracker.GameStateChangeTracker>();
        
        // Effect Flags are not considered part of the game state and do not need to be tracked.
        serviceBuilder.TryAddScoped<IEffectFlagRepository, EffectFlagRepository.EffectFlagRepository>();
        
        // Register repositories as tracked repositories, to update game state when mutated.
        serviceBuilder.RegisterTrackedRepository<IAbilityRepository, AbilityRepository.AbilityRepository>();
        serviceBuilder.RegisterTrackedRepository<IAbilityStackRepository, AbilityStackRepository.AbilityStackRepository>();
        serviceBuilder.RegisterTrackedRepository<IGameCardRepository, GameCardRepository.GameCardRepository>();
        serviceBuilder.RegisterTrackedRepository<IGameFieldRepository, GameFieldRepository.GameFieldRepository>();
        serviceBuilder.RegisterTrackedRepository<IGameCharacterRepository, GameCharacterRepository.GameCharacterRepository>();
        serviceBuilder.RegisterTrackedRepository<IGameStateRepository, GameStateRepository.GameStateRepository>();
        return serviceBuilder;
    }

    private static IServiceCollection RegisterTrackedRepository<TInterface, TImplementation>(this IServiceCollection serviceBuilder)
        where TInterface : class
        where TImplementation : class, TInterface
    {
        serviceBuilder.TryAddScoped<TImplementation>();
        serviceBuilder.TryAddScoped(sp =>
            TrackedRepositoryProxy<TInterface>.Create(
                sp.GetRequiredService<TImplementation>(),
                sp.GetRequiredService<IGameStateChangeTracker>()));
        return serviceBuilder;
    }
}
