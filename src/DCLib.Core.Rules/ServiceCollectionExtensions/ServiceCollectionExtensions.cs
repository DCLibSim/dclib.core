namespace DCLib.Core.Rules.ServiceCollectionExtensions;

using AbilityActivationService;
using AbilityStateServices;
using AtomicActions;
using BaseQueryServices;
using DerivedQueryServices;
using GameplayServices;
using Microsoft.Extensions.DependencyInjection;
using Repositories;

public static class ServiceCollectionExtensions
{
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
            .RegisterAtomicActionServices()
            .RegisterGameplayServices();
    }
}