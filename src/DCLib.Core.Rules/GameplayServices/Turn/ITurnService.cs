namespace DCLib.Core.Rules.GameplayServices.Turn;

using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Provides internal turn operations.
/// </summary>
internal interface ITurnService
{
    /// <summary>
    /// Gets the turn's phase and step.
    /// </summary>
    /// <returns>The turn's phase and step.</returns>
    public (TurnPhase currentPhase, int phaseStep) GetTurnPhase();
    
    /// <summary>
    /// Gets the current turn player.
    /// </summary>
    /// <returns>Gets the current turn player.</returns>
    public Player GetTurnPlayer();

    /// <summary>
    /// Checks if the turn player's turn end condition has been met.
    /// </summary>
    /// <returns></returns>
    public bool IsTurnEndConditionMet();

    /// <summary>
    /// Unsuspends the player's characters as part of the start of their turn.
    /// </summary>
    /// <param name="player">The player whose characters are unsuspended.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    public Task StartOfTurnUnsuspendCharacters(Player player, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves to the next step within the current phase.
    /// </summary>
    /// <returns>The new phase step.</returns>
    public int IncrementPhaseStep();

    /// <summary>
    /// Moves the game to the next phase of the turn.
    /// </summary>
    /// <returns>
    /// <c>true</c> if the game advanced to another phase; <c>false</c> if there is no next phase
    /// (the turn is over).
    /// </returns>
    public bool AdvanceToNextPhase();

    /// <summary>
    /// Starts a new turn, handing the turn to the next player and resetting the phase and step.
    /// </summary>
    public void StartNewTurn();

    /// <summary>
    /// Cancels the turn ending step, so that the turn is no longer ending.
    /// </summary>
    /// <returns><c>true</c> if the turn ending step was in progress and has been cancelled.</returns>
    public bool CancelTurnEndingStep();

    /// <summary>
    /// Starts the turn ending step, which begins the process of ending the current turn.
    /// </summary>
    /// <returns><c>true</c> if the turn ending step was started.</returns>
    public bool StartTurnEndingStep();
}