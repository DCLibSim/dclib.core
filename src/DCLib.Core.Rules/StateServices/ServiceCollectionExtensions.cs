namespace DCLib.Core.Rules.StateServices;

using AppliedEffect;
using ManualAbility;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reset;
using Services;
using TriggeredAbilityStack;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterAbilityStateServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IAppliedEffectService, AppliedEffectService>();
        serviceBuilder.TryAddScoped<IManualAbilityService, ManualAbilityService>();
        serviceBuilder.TryAddScoped<ITriggeredAbilityStackService, TriggeredAbilityStackService>();
        serviceBuilder.TryAddScoped<AttackService>();
        serviceBuilder.TryAddScoped<ResetService>();
        return serviceBuilder;
    }
}