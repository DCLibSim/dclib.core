namespace DCLib.Core.Rules.Services.ServiceCollectionExtensions;

using AbilityStateServices;
using AbilityStateServices.Activatable;
using AbilityStateServices.Procedures;
using AtomicActions;
using AtomicActions.Turn;
using DerivedQueryServices;
using DerivedQueryServices.Cards;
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
        serviceBuilder.RegisterObjectQueryUtilities();
        serviceBuilder.RegisterAbilityStateServices();
        serviceBuilder.RegisterAtomicActionServices();
        
        serviceBuilder.TryAddScoped<IProcedureService, ProcedureService>();
        serviceBuilder.TryAddScoped<IQueryCardService, QueryCardService>();
        serviceBuilder.TryAddScoped<IGameStateService, GameStateService>();
        serviceBuilder.TryAddScoped<PlayCardService>();
        serviceBuilder.TryAddScoped<ITurnService, TurnService>();
        serviceBuilder.TryAddScoped<PlayerActionService>();
        serviceBuilder.TryAddScoped<QuickAbilityService>();
        return serviceBuilder;
    }
}
