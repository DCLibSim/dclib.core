namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Services.AbilityService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterPublicApiServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IAbilityService, AbilityService>();
        return serviceBuilder;
    }
}