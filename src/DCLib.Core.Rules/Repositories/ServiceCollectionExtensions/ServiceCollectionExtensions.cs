namespace DCLib.Core.Rules.Repositories.ServiceCollectionExtensions;

using AbilityRepository;
using AbilityStackRepository;
using EffectFlagRepository;
using GameCardRepository;
using GameCharacterRepository;
using GameFieldRepository;
using GameStateChangeTracker;
using GameStateRepository;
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
        serviceBuilder.TryAddScoped<IGameStateChangeTracker, GameStateChangeTracker>();
        
        // Register two separate instances of the Effect Flag repository for the two different interface
        // responsibilities.
        // Effect Flags are not considered part of the game state and do not need to be tracked.
        serviceBuilder.TryAddScoped<IActivationCountRepository, EffectFlagRepository>();
        serviceBuilder.TryAddScoped<IEffectFlagRepository, EffectFlagRepository>();
        
        // Register repositories as tracked repositories, to update game state when mutated.
        serviceBuilder.RegisterTrackedRepository<IAbilityRepository, AbilityRepository>();
        serviceBuilder.RegisterTrackedRepository<IAbilityStackRepository, AbilityStackRepository>();
        serviceBuilder.RegisterTrackedRepository<IGameCardRepository, GameCardRepository>();
        serviceBuilder.RegisterTrackedRepository<IGameFieldRepository, GameFieldRepository>();
        serviceBuilder.RegisterTrackedRepository<IGameCharacterRepository, GameCharacterRepository>();
        serviceBuilder.RegisterTrackedRepository<IGameStateRepository, GameStateRepository>();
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
