namespace DCLib.Core.Rules;

using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameStateService.Types;
using AtomicActions;
using Data.Types;
using DCLib.Core.Data;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Services;
using DCLib.Core.Rules.Services.Ability;
using Microsoft.Extensions.DependencyInjection;
using QueryServices.Cards;
using QueryServices.Characters;
using QueryServices.Field;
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
    private readonly QueryCharacterService queryCharacterService;
    private readonly IQueryCardService queryCardService;
    private readonly IDigivolutionService digivolutionService;
    private readonly AttackService attackService;
    private readonly MoveZoneService moveZoneService;
    private readonly QueryFieldService queryFieldService;
    private readonly ResetService resetService;

    /// <summary>
    /// Default constructor for creating a puzzle handler.
    /// </summary>
    /// <param name="serviceProvider"></param>
    /// <param name="gameMessageService"></param>
    public PuzzleHandler(
        IServiceProvider serviceProvider,
        IGameMessageService gameMessageService)
    {
        this.gameMessageService = gameMessageService;
        this.queryCardService = serviceProvider.GetRequiredService<IQueryCardService>();
        this.abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        this.attackService = serviceProvider.GetRequiredService<AttackService>();
        this.moveZoneService = serviceProvider.GetRequiredService<MoveZoneService>();
        this.triggeredAbilityStackService = serviceProvider.GetRequiredService<ITriggeredAbilityStackService>();
        this.gameStateService = serviceProvider.GetRequiredService<IGameStateService>();
        this.playerActionService = serviceProvider.GetRequiredService<PlayerActionService>();
        this.queryCharacterService = serviceProvider.GetRequiredService<QueryCharacterService>();
        this.queryFieldService = serviceProvider.GetRequiredService<QueryFieldService>();
        this.digivolutionService = serviceProvider.GetRequiredService<IDigivolutionService>();
        this.resetService = serviceProvider.GetRequiredService<ResetService>();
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
        var (player, abilities) = triggeredAbilityStackService.GetTriggeredAbilitiesToActivate();
        var abilitiesToActivate = abilities.Select(ability => ability.AbilityIdentifier);
        if (abilitiesToActivate.Any())
        {
            var chosenAbility = await gameMessageService.ChooseAbility(player, abilitiesToActivate, cancellationToken: cancellationToken);
            playerActionService.ActivateTriggeredAbility(chosenAbility!.Value);
            await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
            return;
        }

        resetService.ResetAllForEvent(ResetEvent.StackResolved);
        moveZoneService.ClearSavedRemovedCharacters();
        
        // If an attack is in process and has changed something, we should return to make sure we repeat the entire handler orchestration.
        if (await HandleAttackTransition(cancellationToken))
        {
            return;
        }

        // If the turn transition has processed something, we should return to make sure we repeat the entire handler orchestration.
        if (await HandleTurnTransition(cancellationToken))
        {
            return;
        }
        
        // If the Phase has transitioned in some way, return so we make sure to repeat the entire handler orchestration.
        // The only way to proceed is to be in the Main Phase with no effects triggered, which is the only point in time where we would be in an open game state.
        if (await HandlePhaseTransition(cancellationToken))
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
        return moveZoneService.CreateCard(player, card, location);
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
        var gameCard = queryCardService.GetCardById(topCard);
        return moveZoneService.CreateCharacter(gameCard, player, location)?.CharacterIdentifier
            ?? throw new InvalidOperationException($"Failed to create character from card {topCard}.");
    }

    /// <summary>
    /// Registers an ability to a card.
    /// </summary>
    /// <param name="abilityId">The ability to register.</param>
    /// <param name="handler">The card that handles the ability.</param>
    /// <returns>The identifier of the registered ability.</returns>
    public AbilityId RegisterAbility(AbilityId abilityId, GameCardId handler) =>
        abilityService.RegisterAbility(abilityId, handler);

    private async Task<bool> HandleAttackTransition(CancellationToken cancellationToken)
    {
        // Get the step of the attack we are in.
        var attackStep = gameStateService.GetAttackStep();
        if (attackStep is null)
        {
            return false;
        }
        
        // Handle the step of the attack process we are in.
        var (attackerId, attackTargetId, _, _, attackingPlayer, defendingPlayer) = gameStateService.GetAttackState();
        var attacker = attackerId is not null ? queryCharacterService.GetCharacter(attackerId.Value) : null;
        var attackTarget = attackTargetId is not null ? queryCharacterService.GetCharacter(attackTargetId.Value) : null;
        switch (attackStep)
        {
            case AttackStep.Declaration:
                // As the attack's "when attack" effects should've triggered already before this by the attack declaration method.
                // We simply need to trigger Counter effects and progress to Counter step.
                attackService.ProceedToCounterStep(attackingPlayer);
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                return true;
            case AttackStep.Counter:
                // Let the defending player activate a counter effect.
                await attackService.ActivateCounterEffect(defendingPlayer, attacker, attackingPlayer, cancellationToken);
                attackService.ProceedToBlockerStep();
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                return true;
            case AttackStep.Blocker:
                if (attackerId is null)
                {
                    attackService.ProceedToEndOfAttack(attackerId, attackingPlayer);
                    await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                    return true;
                }
                
                // Let the opponent choose a different character with the <Blocker> effect to block with.s
                var allowedBlockers = attackService.GetBlockerOptions(defendingPlayer).ToArray();
                if (allowedBlockers.Length > 0)
                {
                    var selectedBlockerId = await gameMessageService.ChooseCharacter(
                        player: defendingPlayer,
                        characters: allowedBlockers,
                        cancellable: true,
                        cancellationToken: cancellationToken);
                    var selectedBlocker = selectedBlockerId is not null
                        ? queryCharacterService.GetCharacter(selectedBlockerId.Value)
                        : null;
                    if (selectedBlocker is not null)
                    {
                        attackService.BlockWithTarget(selectedBlocker);
                    }
                }
                
                // Proceed to next step in attack process.
                attackService.ProceedByResolvingAttackTarget(attackerId, attackingPlayer);
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                return true;
            case AttackStep.Battle:
                if (attacker is null || !queryCharacterService.IsLocation(attacker, Location.BattleArea)
                    || attackTarget is null || !queryCharacterService.IsLocation(attackTarget, Location.BattleArea))
                {
                    attackService.ProceedToEndOfAttack(attacker?.CharacterIdentifier, attackingPlayer);
                    return true;
                }
                
                attackService.PerformBattle(attacker, attackTarget);
                attackService.ProceedToPiercingCheck();
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                return true;
            case AttackStep.PiercingCheck:
                // A step only for checking whether we move to security or end of attack after all effects have resolved.
                // Not a real step of the attack, and does not trigger effects.
                // TODO: Check whether piercing has been applied to the attack state.
                attackService.ProceedByResolvingPiercing(attackerId, attackingPlayer);
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                break;
            case AttackStep.RevealSecurity:
                // Check the attacker's security attack value, perform a security check.
                // Re-check the attacker's security attack value, and continue performing security checks
                // until the number of security checks has matched the attacker's security attack value.
                // Afterwards, skip to the end of attack step.
                var securityAttack = attacker is not null ? queryCharacterService.GetSecurityAttack(attacker) : 0;
                var securityCheckCount = gameStateService.GetAttackSecurityCheckCount();
                if (attacker is null || securityAttack <= securityCheckCount)
                {
                    // If the character's security attack is less than or equal to the number of security cards already checked.
                    // Go to the next step of the attack.
                    attackService.ProceedToSecurityConcluded();
                    await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                    return true;
                }
                
                // Activating the security effect skips the triggered ability process.
                var topSecurityCard = await attackService.PerformSecurityCheck(attackingPlayer, defendingPlayer, cancellationToken);
                
                // If the Security card is a Digimon, we should perform a Battle.
                if (topSecurityCard?.CardData.CardType.HasFlag(CardTypes.Digimon) is true)
                {
                    attackService.ProceedToSecurityBattle();
                }
                else
                {
                    attackService.ProceedToSecurityConcluded();
                }
                
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                return true;
            case AttackStep.SecurityBattle:
                if (attacker is null)
                {
                    attackService.ProceedToSecurityConcluded();
                    return true;
                }

                var revealedSecurityCard = gameStateService.GetAttackSecurityCheck();
                if (revealedSecurityCard is not null)
                {
                    // If the security card is a Digimon.
                    // TODO: Replace with card query service.
                    if (revealedSecurityCard.CardData.CardType.HasFlag(CardTypes.Digimon))
                    {
                        attackService.PerformSecurityBattle(attacker, revealedSecurityCard);
                    }
                    
                    // Trash the security card after the battle has concluded.
                    moveZoneService.TrashCards([revealedSecurityCard], Reason.Rule);
                }
                
                attackService.ProceedToSecurityConcluded();
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                return true;
            case AttackStep.SecurityChecksFinished:
                attackService.ProceedByCheckingSecurityAttack(attacker, attackingPlayer, defendingPlayer);
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                return true;
            case AttackStep.Player:
                // TODO: The attacking player wins the game.
                attackService.ProceedToEndOfAttack(attacker?.CharacterIdentifier, attackingPlayer);
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                return true;
            case AttackStep.EndOfAttack:
                // Trigger End of Attack abilities, proceed to attack cleanup afterwards.
                attackService.ProceedToAttackCleanup();
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                return true;
            case AttackStep.AttackCleanup:
                // Clear out all attack step values, (attack target, attacker, and reset all abilities that get cleaned up at the end of an attack).
                resetService.ResetAllForEvent(ResetEvent.AttackEnd);
                return attackService.FinishAttack();
            case null:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
        
        return false;
    }

    private async Task<bool> HandlePlayerActionChoice(CancellationToken cancellationToken)
    {
        // Get all available gameplay actions.
        var turnPlayer = gameStateService.GetTurnPlayer();
        var openGameActions = await playerActionService.GetOpenGameActions(turnPlayer);
        var chosenGameAction = await gameMessageService.ChooseOpenGameStateAction(turnPlayer, openGameActions, cancellationToken);
        switch (chosenGameAction)
        {
            case PassTurnAction _:
                playerActionService.PassTurn(turnPlayer);
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                break;
            case PlayCardAction playCardAction:
                var playCard = queryCardService.GetCardById(playCardAction.GameCardId) ;
                playerActionService.PlayCard(turnPlayer, playCard);
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                break;
            case ActivateAbilityAction activateAbilityAction:
                playerActionService.ActivateManualAbility(abilityService.GetRegisteredAbilityById(activateAbilityAction.AbilityId));
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                break;
            case AttackAction attackAbilityAction:
                var attacker = queryCharacterService.GetCharacter(attackAbilityAction.AttackerId)
                    ?? throw new InvalidOperationException($"Character was not found for {attackAbilityAction.AttackerId}.");
                var attackTarget = attackAbilityAction.AttackTargetId is { } targetId
                    ? queryCharacterService.GetCharacter(targetId)
                      ?? throw new InvalidOperationException($"Character was not found for {targetId}.")
                    : null;
                playerActionService.DeclareAttack(turnPlayer, attacker, attackTarget);
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                break;
            case ProcedureCardAction digivolveCardAction:
                // Get all available digivolution conditions, even special digivolution requirements.
                var digivolveCard = queryCardService.GetCardById(digivolveCardAction.GameCardId);
                var digivolveCharacter = queryCharacterService.GetCharacter(digivolveCardAction.GameCharacterId) 
                                         ?? throw new InvalidOperationException($"Character was not found for {digivolveCardAction.GameCharacterId}.");
                var availableCardDigivolutions = digivolutionService.GetDigivolutionConditions(digivolveCard, Reason.None, digivolveCharacter)
                    .Where(ability => abilityService.GetTarget(ability)(
                        ability.AbilityIdentifier,
                        digivolveCard.GlobalId,
                        digivolveCharacter.CharacterIdentifier,
                        turnPlayer,
                        null))
                    .Select(ability => ability.AbilityIdentifier);
                
                // Let the player select which digivolution condition to use if multiple are available.
                var abilityId = availableCardDigivolutions.Count() == 1
                    ? availableCardDigivolutions.Single()
                    : await gameMessageService.ChooseAbility(turnPlayer, availableCardDigivolutions, cancellationToken: cancellationToken);
                
                // Perform the digivolution operation.
                playerActionService.DigivolveCard(
                    turnPlayer,
                    digivolveCard,
                    abilityService.GetRegisteredAbilityById(abilityId!.Value),
                    digivolveCharacter);
                
                await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                break;
        }

        return false;
    }

    private async Task<bool> HandlePhaseTransition(CancellationToken cancellationToken)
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
                        await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                        turnService.IncrementPhaseStep();
                        break;
                    case 1:
                        turnService.StartOfTurnUnsuspendCharacters(turnPlayer);
                        await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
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
                        await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
                        turnService.IncrementPhaseStep();
                        break;
                    case 1:
                        gameStateService.DrawCards(turnPlayer, 1);
                        await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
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
                        await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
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
                        await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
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

    private async Task<bool> HandleTurnTransition(CancellationToken cancellationToken)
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
            
            // Reset abilities at the end of a turn.
            resetService.ResetAllForEvent(ResetEvent.TurnEnd);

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
        return await PerformRulesCheckBeforeConcludingCluster(cancellationToken);
    }

    private async Task<bool> PerformRulesCheckBeforeConcludingCluster(CancellationToken cancellationToken = default)
    {
        await PerformRulesCheck(cancellationToken);
        return triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
    }

    private async Task PerformRulesCheck(CancellationToken cancellationToken)
    {
        // Repeat the rules processing check until rules processing cannot be done anymore.
        int changes;
        do
        {
            // Reset changes tracking for this iteration of rules processing.
            changes = 0;
            
            // We delete and trash characters before trashing link cards, because there is no use trashing a link card when the character will be deleted anyways.
            
            // Trash characters that aren't valid characters in the battle area.
            var charactersToTrash = queryFieldService.GetMatchingCharacters(
                0,
                Location.BattleArea,
                Location.BattleArea,
                c => !queryCharacterService.IsValidCharacter(c));
            changes += charactersToTrash.Select(moveZoneService.TrashCharacter)
                .Count(r => r);

            // Delete characters with 0 DP.
            var charactersToDelete = queryFieldService.GetMatchingCharacters(
                0,
                Location.BattleArea,
                Location.BattleArea,
                c => queryCharacterService.IsDigimon(c) && queryCharacterService.GetDp(c) == 0);
            changes += moveZoneService.DeleteCharacters(charactersToDelete, Reason.Rule);

            // Trash linked cards from characters whose linked cards exceed their maximum links.
            var charactersToTrashLinkedCards = queryFieldService.GetMatchingCharacters(
                0,
                Location.BattleArea,
                Location.BattleArea,
                c => queryCharacterService.GetMaximumLinks(c) < c.LinkedCards.Count);
            var allLinksToTrash = new List<GameCardId>();
            foreach (var character in charactersToTrashLinkedCards)
            {
                // TODO: Check which links don't satisfy their link requirement before trashing all of those links and proceeding onwards.
                
                // If the character has a maximum link of 0, just trash all cards in its linked cards and go to the next character.
                var maxLinks = queryCharacterService.GetMaximumLinks(character);
                if (maxLinks <= 0)
                {
                    allLinksToTrash.AddRange(character.LinkedCards);
                    continue;
                }

                // If the character's number of old links is equal to or greater than the number of linked cards to trash.
                // Automatically add all of them to the list of links to trash.
                var numberOfLinksToTrash = character.LinkedCards.Count - maxLinks;
                var cardsToTrash = new List<GameCardId>();
                if (numberOfLinksToTrash >= character.LinkedCards.Count)
                {
                    cardsToTrash.AddRange(character.LinkedCards);
                }

                while (cardsToTrash.Count < numberOfLinksToTrash)
                {
                    var cardToTrash = await gameMessageService.ChooseCard(
                        queryCharacterService.GetController(character),
                        character.LinkedCards.Except(cardsToTrash),
                        false,
                        cancellationToken);
                    cardsToTrash.Add(cardToTrash!.Value);
                }

                // Add the cards to trash to the full list to trash at the same time.
                allLinksToTrash.AddRange(cardsToTrash);
            }

            // Trash all chosen links at the same time.
            changes += moveZoneService.TrashCards(allLinksToTrash.Select(queryCardService.GetCardById), Reason.Rule);
        } while (changes > 0);
    }
}
