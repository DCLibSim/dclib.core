namespace DCLib.Core.Rules;

using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.CardService;
using Abstractions.Services.CharacterService;
using Abstractions.Services.DigivolutionService;
using Abstractions.Services.GameStateService;
using DCLib.Core.Data;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Services;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Services;
using Microsoft.Extensions.DependencyInjection;
using Services.Ability;
using StateServices;

/// <summary>
/// A game service handler for puzzles specifically.
/// </summary>
public sealed class PuzzleHandler
{
    private readonly IAbilityService abilityService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;
    private readonly IGameStateService gameStateService;
    private readonly PlayerActionService playerActionService;
    private readonly IGameMessageService gameMessageService;
    private readonly ITurnService turnService;
    private readonly ICharacterService characterService;
    private readonly ICardService cardService;
    private readonly IDigivolutionService digivolutionService;

    /// <summary>
    /// Default constructor for creating a puzzle handler.
    /// </summary>
    /// <param name="serviceProvider"></param>
    /// <param name="gameMessageService"></param>
    public PuzzleHandler(IServiceProvider serviceProvider,
        IGameMessageService gameMessageService)
    {
        this.gameMessageService = gameMessageService;
        this.abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        this.triggeredAbilityStackService = serviceProvider.GetRequiredService<ITriggeredAbilityStackService>();
        this.gameStateService = serviceProvider.GetRequiredService<IGameStateService>();
        this.playerActionService = serviceProvider.GetRequiredService<PlayerActionService>();
        this.cardService = serviceProvider.GetRequiredService<ICardService>();
        this.characterService = serviceProvider.GetRequiredService<ICharacterService>();
        this.digivolutionService = serviceProvider.GetRequiredService<IDigivolutionService>();
        this.turnService = serviceProvider.GetRequiredService<ITurnService>();
    }

    /// <summary>
    /// Handles the main game loop, processing triggered abilities and player actions asynchronously.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task HandleAsync(CancellationToken cancellationToken = default)
    {
        // If there are triggered abilities resolve those first.
        var (player, abilitiesToActivate) = triggeredAbilityStackService.GetTriggeredAbilitiesToActivate();
        if (abilitiesToActivate.Any())
        {
            var chosenAbility = await gameMessageService.ChooseAbility(player, abilitiesToActivate, cancellationToken);
            playerActionService.ActivateTriggeredAbility(chosenAbility);
            return;
        }

        if (HandleTurnTransition())
        {
            return;
        }

        // If there are no triggered abilities proceed to next step or phase, unless we are in an Open Game State (Main Phase with no effects triggered).
        if (HandlePhaseTransition())
        {
            return;
        }

        // As we are in an open Game State (Turn Player Main Phase with no effects triggered), the turn player must make a choice to progress the game.
        await HandlePlayerActionChoice(cancellationToken);
    }

    /// <summary>
    /// Initializes the duel puzzle by setting up player fields and executing pending actions.
    /// </summary>
    public void InitializeDuelPuzzle()
    {
        gameStateService.InitializePlayerFields();
    }

    /// <summary>
    /// Adds a card to a specific location on the field as a pending action.
    /// </summary>
    /// <param name="player">The player adding the card.</param>
    /// <param name="card">The card to add.</param>
    /// <param name="location">The location to add the card to.</param>
    /// <returns>An action that returns the GameCardId when executed during InitializeDuelPuzzle.</returns>
    public GameCardId AddCardToLocation(Player player, Card card, Location location)
    {
        return cardService.CreateToken(player, card, location);
    }

    /// <summary>
    /// A method for use in puzzle creation and testing.
    /// Should not exist in the base GameHandler Service.
    /// </summary>
    /// <param name="player">The player creating the character.</param>
    /// <param name="topCard">The top card of the character.</param>
    /// <param name="location">The location to create the character at.</param>
    public GameCharacterId CreateCharacterOnField(Player player, GameCardId topCard, Location location)
    {
        return characterService.PlayCharacter(player, topCard, location);
    }

    private async Task<bool> HandlePlayerActionChoice(CancellationToken cancellationToken)
    {
        // Get all available gameplay actions.
        var turnPlayer = gameStateService.GetTurnPlayer();
        var openGameActions = await playerActionService.GetOpenGameActions(turnPlayer);
        var chosenGameAction = await gameMessageService.ChooseOpenGameStateAction(turnPlayer, openGameActions, cancellationToken);
        switch (chosenGameAction)
        {
            case PassTurnAction passTurnAction:
                playerActionService.PassTurn(turnPlayer);
                break;
            case PlayCardAction playCardAction:
                playerActionService.PlayCard(turnPlayer, playCardAction.GameCardId);
                break;
            case ActivateAbilityAction activateAbilityAction:
                playerActionService.ActivateManualAbility(activateAbilityAction.AbilityId);
                break;
            case DigivolveCardAction digivolveCardAction:
                // Get all available digivolution conditions, even special digivolution requirements.
                var availableCardDigivolutions = digivolutionService.GetDigivolutionConditions(digivolveCardAction.GameCardId, Reason.None)
                    .Where(abilityId => abilityService.GetTarget(abilityId)(
                        abilityId,
                        digivolveCardAction.GameCardId,
                        digivolveCardAction.GameCharacterId,
                        turnPlayer,
                        null));
                
                // Let the player select which digivolution condition to use if multiple are available.
                var abilityId = availableCardDigivolutions.Count() == 1
                    ? availableCardDigivolutions.Single()
                    : await gameMessageService.ChooseAbility(turnPlayer, availableCardDigivolutions, cancellationToken);
                
                // Perform the digivolution operation.
                playerActionService.DigivolveCard(turnPlayer, digivolveCardAction.GameCardId, abilityId, digivolveCardAction.GameCharacterId);
                break;
        }

        return false;
    }

    private bool HandlePhaseTransition()
    {
        var turnPlayer = gameStateService.GetTurnPlayer();
        var (currentPhase, phaseStep) = gameStateService.GetTurnPhase();
        switch (currentPhase)
        {
            case TurnPhase.Unsuspend:
                switch (phaseStep)
                {
                    case 0:
                        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
                        {
                            TriggerEvent = TriggerEvent.TurnStart,
                            ReasonPlayer = turnPlayer,
                            EventReason = Reason.Rule,
                        });
                        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
                        turnService.IncrementPhaseStep();
                        break;
                    case 1:
                        turnService.StartOfTurnUnsuspendCharacters(turnPlayer);
                        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
                        turnService.IncrementPhaseStep();
                        break;
                    case 2:
                        // Phase is complete, advance to Draw phase
                        turnService.AdvanceToNextPhase();
                        break;
                }

                return true;
            case TurnPhase.Draw:
                switch (phaseStep)
                {
                    case 0:
                        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
                        {
                            TriggerEvent = TriggerEvent.DrawStart,
                            ReasonPlayer = turnPlayer,
                            EventReason = Reason.Rule,
                        });
                        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
                        turnService.IncrementPhaseStep();
                        break;
                    case 1:
                        gameStateService.DrawCards(turnPlayer, 1);
                        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
                        turnService.IncrementPhaseStep();
                        break;
                    case 2:
                        // Phase is complete, advance to Breeding phase
                        turnService.AdvanceToNextPhase();
                        break;
                }

                return true;
            case TurnPhase.Breeding:
                switch (phaseStep)
                {
                    case 0:
                        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
                        {
                            TriggerEvent = TriggerEvent.TurnStart,
                            ReasonPlayer = turnPlayer,
                            EventReason = Reason.Rule,
                        });
                        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
                        turnService.IncrementPhaseStep();
                        break;
                    case 1:
                        // If the player has a character in the breeding area, they may choose to move out.
                        // If the player does not have a character in the breeding area, they may choose to hatch.
                        turnService.IncrementPhaseStep();
                        break;
                    case 2:
                        // Phase is complete, advance to Main phase
                        turnService.AdvanceToNextPhase();
                        break;
                }

                return true;
            case TurnPhase.Main:
                switch (phaseStep)
                {
                    case 0:
                        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
                        {
                            TriggerEvent = TriggerEvent.MainStart,
                            ReasonPlayer = turnPlayer,
                            EventReason = Reason.Rule,
                        });
                        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
                        turnService.IncrementPhaseStep();
                        return true;
                    case 1:
                        // This step of the main phase is the final step, we should not progress the step count any further.
                        // The only to reset the phase step count is to end the turn.
                        break;                        
                }

                return false;
            default:
                throw new ArgumentOutOfRangeException($"New Phase is unhandled by HandlePhaseTransition, update the method to handle the new phase {currentPhase}.");
        }
    }

    private bool HandleTurnTransition()
    {
        // Ruling Note: While no active ruling exists as there is no such thing as an "End of Phase" effect, we do know that
        // if the turn player's memory is less than 0 at any point in a phase while there are no pending abilities,
        // the turn should immediately end without progressing to the next phase.
        // As such, it is not possible to end the turn on Phase Step 0 of any Phase, because no effects have triggered upon ending the phase, but before the
        // next phase starts.
        
        // If the turn player's memory is less than 0, we should end the turn pre-emptively.
        // Some effects may change the value to compare against (e.g. Fenriloogamon), so this needs to be handled by checking continuous abilities for the correct value.
        var turnPlayer = gameStateService.GetTurnPlayer();
        var turnEndCondition = -1; // TODO: Get this value from continuous abilities instead of hardcoding it, default to -1 if no continuous abilities exist.
        if (gameStateService.GetMemory(turnPlayer) > turnEndCondition)
        {
            // Cancel the turn ending step, as the condition is no longer met.
            // There is no player interaction between here and the unsuspend phase, so we don't need to return true to re-check the game state.
            turnService.CancelTurnEndingStep();
            return false;
        }

        // Check if the game already entered "Turn End Step".
        // If not, progress to the "Turn End Step" of the current phase, and trigger any abilities that trigger at the end of turn.
        if (!turnService.StartTurnEndingStep())
        {
            // Otherwise, progress to the next turn.
            turnService.StartNewTurn();

            // TODO: Double check if we need to return here, as it currently stands no issues exist instantly ending and then moving to unsuspend phase processing.
            // Noting, effects do not trigger here so there is no player decisions to be made and return back to.
            return false;
        }

        // Immediately trigger any abilities trigger after entering "Turn End Step", the turn end step will be paused until they are resolved, and
        // if the turn end condition is no longer met after resolving those abilities, the turn will continue as normal.
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.TurnEnd,
            ReasonPlayer = turnPlayer,
            EventReason = Reason.Rule,
        });
        return triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
    }
}
