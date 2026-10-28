namespace DCLib.Core.Rules.AbilityStateServices;

using AppliedEffect;
using GameplayServices.Attack;
using ManualAbility;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reset;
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