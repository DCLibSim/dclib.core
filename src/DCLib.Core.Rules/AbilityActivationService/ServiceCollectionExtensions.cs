namespace DCLib.Core.Rules.AbilityActivationService;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuickActivate;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterAbilityActivatingServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IAbilityActivateService, AbilityActivateService>();
        return serviceBuilder;
    }
}