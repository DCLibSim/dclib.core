namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;

public partial interface IGameStateService
{
    /// <summary>
    /// Gets the current turn phase.
    /// </summary>
    /// <returns>The phase of the current turn.</returns>
    public TurnPhase GetTurnPhase();
}