namespace DCLib.Core.Rules.AtomicActions.Turn;

using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Provides internal turn operations.
/// </summary>
internal interface ITurnService
{
    public void StartOfTurnUnsuspendCharacters(Player player);
    public int IncrementPhaseStep();
    public bool AdvanceToNextPhase();
    public void StartNewTurn();
    public bool CancelTurnEndingStep();
    public bool StartTurnEndingStep();
}
