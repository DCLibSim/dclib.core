namespace DCLib.Core.Rules.GameplayServices;

using DCLib.Core.Rules.AbilityStateServices;
using DCLib.Core.Rules.AbilityStateServices.Activatable;
using DCLib.Core.Rules.AbilityStateServices.Procedures;
using DCLib.Core.Rules.AtomicActions;
using DCLib.Core.Rules.DerivedQueryServices;
using DCLib.Core.Rules.DerivedQueryServices.Cards;
using ManualAction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Play;
using Turn;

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
        serviceBuilder.TryAddScoped<PlayCardService>();
        serviceBuilder.TryAddScoped<ITurnService, TurnService>();
        serviceBuilder.TryAddScoped<PlayerActionService>();
        serviceBuilder.TryAddScoped<QuickAbilityService>();
        return serviceBuilder;
    }
}
