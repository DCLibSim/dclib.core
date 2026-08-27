namespace DCLib.Core.Rules.FieldQueryUtilities;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterFieldQueryUtilities(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IQueryAbilityService, QueryAbilityService>();
        serviceBuilder.TryAddScoped<QueryFieldService>();
        serviceBuilder.TryAddScoped<CharacterQueryService>();
        return serviceBuilder;
    }
}