namespace DCLib.Core.Rules.Repositories.ServiceCollectionExtensions;

using AbilityRepository;
using AbilityStackRepository;
using GameCardRepository;
using GameCharacterRepository;
using GameFieldRepository;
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
        serviceBuilder.TryAddScoped<IAbilityRepository, AbilityRepository>();
        serviceBuilder.TryAddScoped<IAbilityStackRepository, AbilityStackRepository>();
        serviceBuilder.TryAddScoped<IGameCardRepository, GameCardRepository>();
        serviceBuilder.TryAddScoped<IGameFieldRepository, GameFieldRepository>();
        serviceBuilder.TryAddScoped<IGameCharacterRepository, GameCharacterRepository>();
        serviceBuilder.TryAddScoped<IGameStateRepository, GameStateRepository>();
        return serviceBuilder;
    }
}
