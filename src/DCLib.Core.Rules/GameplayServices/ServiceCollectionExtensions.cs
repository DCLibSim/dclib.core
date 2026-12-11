namespace DCLib.Core.Rules.GameplayServices;

using Attack;
using GameHandlers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Play;
using PlayerAction;
using Procedure;
using Selection;
using SetUp;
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
    public static IServiceCollection RegisterGameplayServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<AttackService>();
        serviceBuilder.TryAddScoped<PlayerActionService>();
        serviceBuilder.TryAddScoped<PlayCardService>();
        serviceBuilder.TryAddScoped<IProcedureActionService, ProcedureActionService>();
        serviceBuilder.TryAddScoped<ISelectionService, SelectionService>();
        serviceBuilder.TryAddScoped<SetUpService>();
        serviceBuilder.TryAddScoped<ITurnService, TurnService>();
        return serviceBuilder;
    }
}
