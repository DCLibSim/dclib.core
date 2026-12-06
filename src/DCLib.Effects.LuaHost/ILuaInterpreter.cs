namespace DCLib.Effects.LuaHost;

using DCLib.Core.Rules.Abstractions.Models;

/// <summary>
/// The Lua interpreter for one game: loads the card scripts and registers the abilities they define onto the cards in play.
/// This is the entry point an app (the server, the client, or the Tester Console App) uses to run card scripts.
/// </summary>
/// <remarks>
/// <para>
/// <b>One interpreter per game.</b> Each game owns one Lua state, so resolve this from the game's own dependency injection scope
/// (<c>serviceProvider.CreateScope()</c>), the same scope the rules engine's services come from. Two games must never share an
/// interpreter: they would share Lua values, card definitions and abilities.
/// </para>
/// <para>
/// <b>Setup.</b> Register the engine, the host and the two things the host needs from the app:
/// </para>
/// <code>
/// services.RegisterPuzzleHandler();                      // DCLib.Core.Rules
/// services.RegisterPublicApiServices();                  // DCLib.Core.Rules
/// services.AddDcLibLuaHost();                            // DCLib.Effects.LuaHost
/// services.AddSingleton&lt;IGameMessageService, MyGameMessageService&gt;();   // how the game asks the players to choose
/// services.AddSingleton&lt;ILuaScriptSource, MyScriptSource&gt;();           // where Game.LoadScript reads scripts from
/// </code>
/// <para>
/// <b>Use.</b> Call <see cref="InitialiseAsync"/> once, then <see cref="RegisterCardAbilitiesAsync"/> for each card as it enters
/// the game (after the engine has given the card its <see cref="GameCardId"/>).
/// </para>
/// </remarks>
public interface ILuaInterpreter : IDisposable
{
    /// <summary>
    /// Creates the Lua state, runs the shared initialisation script, then runs every card script and stores the ability
    /// definition each one declares. Nothing is registered with the game yet; that happens per card in
    /// <see cref="RegisterCardAbilitiesAsync"/>.
    /// </summary>
    /// <param name="initialiseScript">The source of the shared initialisation script (<c>Initialise.lua</c>). It can load other scripts with
    /// <c>Game.LoadScript</c>, which reads through the app's <see cref="ILuaScriptSource"/>.</param>
    /// <param name="cardScripts">The source of each card script, keyed by card number (for example <c>"ST1-03"</c>).</param>
    /// <param name="cancellationToken">Cancels script loading.</param>
    /// <exception cref="ArgumentNullException"><paramref name="initialiseScript"/> or <paramref name="cardScripts"/> is null.</exception>
    /// <exception cref="InvalidOperationException">The interpreter has already been initialised.</exception>
    /// <exception cref="OperationCanceledException">Loading was cancelled.</exception>
    /// <remarks>If a script fails to load the exception propagates and the interpreter is not usable; dispose it and create a new one.</remarks>
    public Task InitialiseAsync(
        string initialiseScript,
        IReadOnlyDictionary<string, string> cardScripts,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers the abilities a card script defines onto one card in the game.
    /// </summary>
    /// <param name="card">The card in the game that receives the abilities.</param>
    /// <param name="cardNumber">The card's number, which picks the script (for example <c>"ST1-03"</c>).</param>
    /// <param name="cancellationToken">Cancels registration.</param>
    /// <returns><see langword="true"/> if a script defined abilities for the card; <see langword="false"/> if the interpreter is not initialised, or
    /// the card number has no script or no <c>initial_function</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="cardNumber"/> is null.</exception>
    /// <exception cref="OperationCanceledException">Registration was cancelled.</exception>
    public Task<bool> RegisterCardAbilitiesAsync(
        GameCardId card,
        string cardNumber,
        CancellationToken cancellationToken = default);
}
