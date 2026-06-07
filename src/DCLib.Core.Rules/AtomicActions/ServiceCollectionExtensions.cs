namespace DCLib.Core.Rules.AtomicActions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterAtomicActionServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<AtomicActionService>();
        serviceBuilder.TryAddScoped<MoveZoneService>();
        return serviceBuilder;
    }
}