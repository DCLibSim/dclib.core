namespace DCLib.Core.Rules.DerivedQueryServices;

using DCLib.Core.Rules.DerivedQueryServices.Cards;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterDerivedQueryUtilities(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IQueryCardService, QueryCardService>();
        serviceBuilder.TryAddScoped<IQueryCharacterService, QueryCharacterService>();
        return serviceBuilder;
    }
}