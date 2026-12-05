namespace DCLib.Core.Rules.DerivedAbilityServices;

using Activate;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterAbilityActivatingServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IAbilityActivateService, AbilityActivateService>();
        return serviceBuilder;
    }
}