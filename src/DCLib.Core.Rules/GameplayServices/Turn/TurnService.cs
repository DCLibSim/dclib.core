namespace DCLib.Core.Rules.GameplayServices.Turn;

using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Character;
using DCLib.Core.Rules.BaseQueryServices.Field;
using DCLib.Core.Rules.Repositories.GameStateRepository;

/// <summary>
/// Service for managing turn-related operations.
/// </summary>
internal sealed class TurnService : ITurnService
{
    private readonly ICharacterActionService characterActionService;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IQueryFieldService queryFieldService;

    public TurnService(
        ICharacterActionService characterActionService,
        IGameStateRepository gameStateRepository,
        IQueryFieldService queryFieldService)
    {
        this.characterActionService = characterActionService;
        this.queryFieldService = queryFieldService;
        this.gameStateRepository = gameStateRepository;
    }

    public (TurnPhase currentPhase, int phaseStep) GetTurnPhase()
    {
        return (gameStateRepository.GetTurnPhase(), gameStateRepository.GetTurnPhaseStep());
    }

    public Player GetTurnPlayer()
    {
        return gameStateRepository.GetTurnPlayer();
    }

    public bool IsTurnEndConditionMet()
    {
        // TODO: Check the applied effects for if the turn ending condition has been changed.
        var turnEndMemory = -1;
        var player = gameStateRepository.GetTurnPlayer();
        return gameStateRepository.GetMemory(player) <= turnEndMemory;
    }

    public void StartOfTurnUnsuspendCharacters(Player player)
    {
        // Unsuspend all characters for the player
        // TODO: Unsuspend Digimon the opponent has affected by <Reboot>.
        var allCharacters = queryFieldService.GetMatchingCharacters(
            player,
            Location.Field,
            Location.Unknown,
            null,
            null);

        characterActionService.Unsuspend(allCharacters);
    }

    public int IncrementPhaseStep()
    {
        return gameStateRepository.IncrementPhaseStep();
    }

    public bool AdvanceToNextPhase()
    {
        // Handle the phase transition in the service, as there may be additional logic required
        // for special effects that may skip a specific phase.
        var turnPhase = gameStateRepository.GetTurnPhase();
        switch (turnPhase)
        {
            case TurnPhase.Unsuspend:
                gameStateRepository.AdvanceToPhase(TurnPhase.Draw);
                return true;
            case TurnPhase.Draw:
                gameStateRepository.AdvanceToPhase(TurnPhase.Breeding);
                return true;
            case TurnPhase.Breeding:
                gameStateRepository.AdvanceToPhase(TurnPhase.Main);
                return true;
            case TurnPhase.Main:
            default:
                // There is no phase past the Main Phase, and the Main Phase cannot end unless the turn ends.
                return false;
        }
    }

    public void StartNewTurn()
    {
        gameStateRepository.NewTurn();
        gameStateRepository.SetTurnEndingStep(false);

        // TODO: Move trigger of abilities to this service away from the Puzzle Handler.
    }

    public bool CancelTurnEndingStep()
    {
        return gameStateRepository.SetTurnEndingStep(false);
    }

    public bool StartTurnEndingStep()
    {
        return gameStateRepository.SetTurnEndingStep(true);
    }
}
