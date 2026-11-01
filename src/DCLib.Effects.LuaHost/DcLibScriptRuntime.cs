namespace DCLib.Effects.LuaHost;

using Ability;
using Builder;
using DCLib.Core.Rules.Abstractions.Models;
using NuLua;
using NuLua.Lua54;

/// <summary>
/// The main entry-point for Lua-scripted card abilities.
/// </summary>
internal sealed class DcLibScriptRuntime : IDisposable
{
    private readonly IServiceProvider serviceProvider;

    private readonly LuaStateBuilder<Lua54State> luaStateBuilder;

    private ILuaState? luaState;

    public DcLibScriptRuntime(IServiceProvider serviceProvider)
    {
        this.serviceProvider = serviceProvider;
        this.luaStateBuilder = new LuaStateBuilder<Lua54State>(serviceProvider, Lua54State.Create);
    }

    /// <summary>
    /// Loads the initialisation script and card-specific scripts.
    /// </summary>
    /// <param name="initialiseScript">The shared initialisation script.</param>
    /// <param name="individualCardScripts">Scripts keyed by card number.</param>
    /// <param name="cancellationToken">Cancels script loading.</param>
    public Task InitialiseAsync(
        string initialiseScript,
        Dictionary<string, string> individualCardScripts,
        CancellationToken cancellationToken = default)
    {
        luaStateBuilder.AddScript(initialiseScript);

        // Set up Ability Table.
        luaStateBuilder.RegisterAbilityTable();

        return Task.CompletedTask;
    }

    /// <summary>
    /// Registers the abilities defined by a card script onto one card instance.
    /// </summary>
    /// <param name="card">The card instance receiving the abilities.</param>
    /// <param name="cardNumber">The card number whose script defines the abilities.</param>
    /// <param name="cancellationToken">Cancels ability registration.</param>
    /// <returns><see langword="true"/> if a script defined the card's abilities.</returns>
    public Task<bool> RegisterCardAbilitiesAsync(
        GameCardId card,
        string cardNumber,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public void Dispose()
    {
        luaState?.Dispose();
    }
}
