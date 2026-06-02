namespace DCLib.Core.Rules.Services.ServiceCollectionExtensions;

using Ability;
using Abstractions.Services.AbilityService;
using Abstractions.Services.CardService;
using Abstractions.Services.CharacterService;
using Abstractions.Services.DigivolutionService;
using Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Services;
using EntityServices;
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
        serviceBuilder.TryAddScoped<IAbilityService, AbilityService>();
        serviceBuilder.TryAddScoped<IAbilityStackService, AbilityStackService>();
        serviceBuilder.TryAddScoped<IAbilityContextService, AbilityContextService>();
        serviceBuilder.TryAddScoped<ICardService, CardService>();
        serviceBuilder.TryAddScoped<ICharacterService, CharacterService>();
        serviceBuilder.TryAddScoped<IGameStateService, GameStateService>();
        serviceBuilder.TryAddScoped<GameplayService>();
        serviceBuilder.TryAddScoped<ITurnService, TurnService>();
        serviceBuilder.TryAddScoped<PlayerActionService>();
        serviceBuilder.TryAddScoped<PlayerService>();
        serviceBuilder.TryAddScoped<IContinuousAbilityService, ContinuousAbilityService>();
        serviceBuilder.TryAddScoped<IDigivolutionService, DigivolutionService>();
        serviceBuilder.TryAddScoped<IManualAbilityService, ManualAbilityService>();
        return serviceBuilder;
    }
}
