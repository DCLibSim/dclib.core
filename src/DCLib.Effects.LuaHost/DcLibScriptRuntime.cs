namespace DCLib.Effects.LuaHost;

using DCLib.Core.Rules.Abstractions.Models;

/// <summary>
/// The main entry-point for Lua-scripted card abilities.
/// </summary>
internal sealed class DcLibScriptRuntime : IDisposable
{
    /// <summary>
    /// Initializes the Lua runtime and registers its functions.
    /// </summary>
    /// <param name="serviceProvider">The services used by registered Lua functions.</param>
    /// <param name="cancellationToken">Cancels initialization.</param>
    public Task InitialiseAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    /// <summary>
    /// Loads the initialization script and card-specific scripts.
    /// </summary>
    /// <param name="initialiseScript">The shared initialization script.</param>
    /// <param name="individualCardScripts">Scripts keyed by card number.</param>
    /// <param name="cancellationToken">Cancels script loading.</param>
    public Task LoadScriptsAsync(
        string initialiseScript,
        Dictionary<string, string> individualCardScripts,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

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
    }
}
