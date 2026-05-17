namespace DCLib.Core.Rules.Abstractions.Services;

using Abstractions.Types;

/// <summary>
/// Service for managing turn-related operations that should not be accessible by effects.
/// </summary>
public interface ITurnService
{
    /// <summary>
    /// Unsuspends all characters for the player at the start of turn.
    /// </summary>
    public void StartOfTurnUnsuspendCharacters(Player player);

    /// <summary>
    /// Increments the current phase step.
    /// </summary>
    /// <returns>
    /// The current phase step value we are on.
    /// </returns>
    public int IncrementPhaseStep();

    /// <summary>
    /// Advances to the next turn phase.
    /// </summary>
    /// <returns>
    /// If the phase was successfully transitioned.
    /// </returns>
    public bool AdvanceToNextPhase();

    /// <summary>
    /// Starts a new turn.
    /// </summary>
    public void StartNewTurn();

    /// <summary>
    /// Cancels the turn ending step.
    /// </summary>
    public bool CancelTurnEndingStep();

    /// <summary>
    /// Starts the turn ending step.
    /// </summary>
    public bool StartTurnEndingStep();
}
