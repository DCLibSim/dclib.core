namespace DCLib.Core.Rules.AtomicActions;

using Character;
using Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Move;

internal static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the services that are used by various internal services for handling rules.
    /// </summary>
    /// <param name="serviceBuilder">The service builder to register the services to.</param>
    /// <returns>The service builder to register the services to.</returns>
    public static IServiceCollection RegisterAtomicActionServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<ICharacterActionService, CharacterActionService>();
        serviceBuilder.TryAddScoped<IMemoryService, MemoryService>();
        serviceBuilder.TryAddScoped<MoveZoneService>();
        return serviceBuilder;
    }
}