namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Services.AbilityService;
using Abstractions.Services.CardService;
using Abstractions.Services.CharacterService;
using Abstractions.Services.GameStateService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Service Collection Extensions for 'DCLib.Core.Rules' Public API interfaces.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the publicly used API Services for manipulating the Game.
    /// </summary>
    /// <param name="serviceBuilder">The service builder to add the service onto.</param>
    /// <returns>The service builder with the services added.</returns>
    public static IServiceCollection RegisterPublicApiServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IAbilityService, AbilityService>();
        serviceBuilder.TryAddScoped<ICardService, CardService>();
        serviceBuilder.TryAddScoped<ICharacterService, CharacterService>();
        serviceBuilder.TryAddScoped<IGameStateService, GameStateService>();
        return serviceBuilder;
    }
}