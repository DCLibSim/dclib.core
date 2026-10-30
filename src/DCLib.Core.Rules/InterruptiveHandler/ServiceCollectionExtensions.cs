namespace DCLib.Core.Rules.InterruptiveHandler;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterInterruptiveHandler(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IInterruptiveHandler, InterruptiveHandler>();
        return serviceBuilder;
    }
}