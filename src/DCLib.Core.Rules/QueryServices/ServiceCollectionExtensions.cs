namespace DCLib.Core.Rules.QueryServices;

using Abilities;
using Characters;
using Field;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterFieldQueryUtilities(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IQueryAbilityService, QueryAbilityService>();
        serviceBuilder.TryAddScoped<IQueryFieldService, QueryFieldService>();
        serviceBuilder.TryAddScoped<QueryCharacterService>();
        return serviceBuilder;
    }
}