namespace DCLib.Effects.Lua;

using Core.Rules.Abstractions.Services.AbilityService;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The main entry-point and orchestrator for 
/// </summary>
internal sealed class DCLibScriptRuntime
{
    public Task InitialiseAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        return Task.CompletedTask;
    }

    public Task LoadScriptsAsync(
        string initialiseScript,
        string[] individualCardScripts,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}