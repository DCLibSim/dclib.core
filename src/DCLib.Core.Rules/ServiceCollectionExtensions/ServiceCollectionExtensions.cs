namespace DCLib.Core.Rules.ServiceCollectionExtensions;

using AbilityStateServices;
using AtomicActions;
using BaseQueryServices;
using DerivedAbilityServices;
using DerivedQueryServices;
using GameHandlers;
using GameplayServices;
using InterruptiveHandler;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Repositories;

/// <summary>
/// Service Collection Extensions for 'DCLib.Core.Rules' Game Handlers.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the puzzle handler alongside its dependencies, resolved as <see cref="IPuzzleHandler"/>.
    /// </summary>
    /// <param name="serviceBuilder">The service collection to add the services to.</param>
    /// <returns>The service collection with the services added.</returns>
    public static IServiceCollection RegisterPuzzleHandler(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.RegisterHandlerServices();
        return serviceBuilder.AddScoped<IPuzzleHandler, PuzzleHandler>();
    }

    private static IServiceCollection RegisterHandlerServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IBaseGameHandler, GameLoopHandler>();
        return serviceBuilder.RegisterGameRepositories()
            .RegisterBaseQueryUtilities()
            .RegisterAbilityStateServices()
            .RegisterDerivedQueryUtilities()
            .RegisterAbilityActivatingServices()
            .RegisterInterruptiveHandler()
            .RegisterAtomicActionServices()
            .RegisterGameplayServices();
    }
}