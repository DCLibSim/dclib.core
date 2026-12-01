namespace DCLib.Core.Rules.AbilityStateServices;

using AppliedEffect;
using Immediate;
using ManualAbility;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Procedures;
using QuickAbility;
using Reset;
using TriggeredAbilityStack;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection RegisterAbilityStateServices(this IServiceCollection serviceBuilder)
    {
        serviceBuilder.TryAddScoped<IAppliedEffectService, AppliedEffectService>();
        serviceBuilder.TryAddScoped<IManualAbilityService, ManualAbilityService>();
        serviceBuilder.TryAddScoped<IProcedureService,  ProcedureService>();
        serviceBuilder.TryAddScoped<IQuickAbilityService, QuickAbilityService>();
        serviceBuilder.TryAddScoped<IImmediateAbilityService, ImmediateAbilityService>();
        serviceBuilder.TryAddScoped<IResetService, ResetService>();
        serviceBuilder.TryAddScoped<ITriggeredAbilityStackService, TriggeredAbilityStackService>();
        return serviceBuilder;
    }
}