namespace DCLib.Core.Rules.Services;

using Abstractions.Services;
using Abstractions.Types;
using AtomicActions;
using FieldQueryUtilities;
using Repositories.GameCharacterRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

/// <summary>
/// Service for managing turn-related operations.
/// </summary>
internal sealed class TurnService : ITurnService
{
    private readonly AtomicActionService atomicActionService;
    private readonly QueryFieldService queryFieldService;
    private readonly IGameStateRepository gameStateRepository;

    public TurnService(
        AtomicActionService atomicActionService,
        QueryFieldService queryFieldService,
        IGameStateRepository gameStateRepository)
    {
        this.atomicActionService = atomicActionService;
        this.queryFieldService = queryFieldService;
        this.gameStateRepository = gameStateRepository;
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

        foreach (var characterId in allCharacters)
        {
            atomicActionService.Unsuspend(characterId);
        }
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
