namespace DCLib.Core.Rules.UnitTests.Architecture;

using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.DerivedAbilityServices.GrantedRegistration;
using DCLib.Core.Rules.PublicServices;
using DCLib.Core.Rules.ServiceCollectionExtensions;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Services.GameHandlerService;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

/// <summary>Focused composition and tier-direction checks for ability source registration.</summary>
public sealed class AbilityRegistrationArchitectureShould
{
    [Fact]
    public void ResolveTheProductionAbilityServiceGraphWithValidationEnabled()
    {
        var services = new ServiceCollection()
            .RegisterPuzzleHandler()
            .RegisterPublicApiServices()
            .AddSingleton(Substitute.For<IGameMessageService>());

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPuzzleHandler>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAbilityService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAbilityGrantRegistrationService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IQueryAbilityService>());
    }

    [Fact]
    public void ResolveTheServiceGraphWhenSourceRegistrationIsWired()
    {
        // The explicit registration here verifies the otherwise valid graph; the
        // production-extension test above ensures this contract is not omitted.
        var services = new ServiceCollection()
            .RegisterPuzzleHandler()
            .RegisterPublicApiServices()
            .AddSingleton(Substitute.For<IGameMessageService>())
            .AddScoped<IAbilityGrantRegistrationService, AbilityGrantRegistrationService>();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPuzzleHandler>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAbilityService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAbilityGrantRegistrationService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IQueryAbilityService>());
    }

    [Fact]
    public void KeepSourceRegistrationDependenciesPointingDownTheServiceTiers()
    {
        // The public facade delegates source registration to the derived registration contract;
        // that lower-tier contract does not depend back on the facade or gameplay layer.
        var assembly = typeof(IPuzzleHandler).Assembly;
        var abilityServiceType = assembly.GetType("DCLib.Core.Rules.PublicServices.AbilityService");
        Assert.NotNull(abilityServiceType);

        var registrationContract = typeof(IAbilityGrantRegistrationService);
        Assert.Equal("DCLib.Core.Rules.DerivedAbilityServices.GrantedRegistration", registrationContract.Namespace);
        Assert.Contains(
            abilityServiceType!.GetConstructors(
                    System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic)
                .SelectMany(constructor => constructor.GetParameters())
                .Select(parameter => parameter.ParameterType),
            parameterType => parameterType == registrationContract);

        var contractDependencies = registrationContract.GetMethods()
            .SelectMany(method => method.GetParameters().Select(parameter => parameter.ParameterType)
                .Append(method.ReturnType))
            .Where(type => type.Namespace is not null)
            .Select(type => type.Namespace!)
            .ToArray();

        Assert.DoesNotContain(contractDependencies, name => name.StartsWith(
            "DCLib.Core.Rules.PublicServices", StringComparison.Ordinal));
        Assert.DoesNotContain(contractDependencies, name => name.StartsWith(
            "DCLib.Core.Rules.GameplayServices", StringComparison.Ordinal));
        Assert.Equal("DCLib.Core.Rules.BaseQueryServices.Abilities", typeof(IQueryAbilityService).Namespace);
    }
}
