namespace DCLib.Core.Rules.BaseQueryServices;

using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.BaseQueryServices.Field;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterBaseQueryUtilities(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IQueryAbilityService, QueryAbilityService>();
        serviceBuilder.TryAddScoped<IQueryFieldService, QueryFieldService>();
        return serviceBuilder;
    }
}