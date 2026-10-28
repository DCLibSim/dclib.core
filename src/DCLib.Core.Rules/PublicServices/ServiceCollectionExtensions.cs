namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Services.AbilityService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterPublicAPIServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IAbilityService, AbilityService>();
        return serviceBuilder;
    }
}