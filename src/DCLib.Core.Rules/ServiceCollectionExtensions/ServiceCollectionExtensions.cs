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
using Repositories;

/// <summary>
/// Service Collection Extensions for 'DCLib.Core.Rules' Game Handlers.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the puzzle handler alongside its dependencies.
    /// </summary>
    /// <param name="serviceBuilder">The service collection to add the services to.</param>
    /// <returns>The service collection with the services added.</returns>
    public static IServiceCollection RegisterPuzzleHandler(this IServiceCollection serviceBuilder)
    {
        return serviceBuilder.RegisterHandlerServices()
            .AddScoped<PuzzleHandler>();
    }

    private static IServiceCollection RegisterHandlerServices(this IServiceCollection serviceBuilder)
    {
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