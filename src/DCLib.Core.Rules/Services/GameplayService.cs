namespace DCLib.Core.Rules.Services;

using System;
using Ability;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using AtomicActions;
using Models;
using QueryServices.Cards;
using QueryServices.Characters;
using StateServices;

/// <summary>
/// Service for gameplay actions that involve orchestrating multiple services.
/// </summary>
internal sealed class GameplayService
{
    private readonly IQueryCardService queryCardService;
    private readonly QueryCharacterService queryCharacterService;
    private readonly IDigivolutionService digivolutionService;
    private readonly IGameStateService gameStateService;
    private readonly IAbilityService abilityService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;
    private readonly MoveZoneService moveZoneService;

    public GameplayService(
        IQueryCardService queryCardService,
        QueryCharacterService queryCharacterService,
        IDigivolutionService digivolutionService,
        IGameStateService gameStateService,
        IAbilityService abilityService,
        ITriggeredAbilityStackService triggeredAbilityStackService,
        MoveZoneService moveZoneService)
    {
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
        this.digivolutionService = digivolutionService;
        this.gameStateService = gameStateService;
        this.abilityService = abilityService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
        this.moveZoneService = moveZoneService;
    }
    
    public bool CanDigivolveAnyCondition(GameCard card, GameCharacter character, RegisteredAbility? reasonAbility, Reason reasonModifier = Reason.None)
    {
        // Check that the card can digivolve from a specific character. If not, prematurely end the 
        if (!digivolutionService.CardIsDigivolveable(card, reasonModifier, character, reasonAbility))
        {
            return false;
        }
        
        var cardController = queryCardService.GetController(card);
        
        // Get the (active) digivolution conditions belonging to the card.
        var digivolutionConditions = digivolutionService.GetDigivolutionConditions(card, reasonModifier, character, reasonAbility)
            // TODO: Checking cost needs to also handle conditional checking of cost reductions, even if some cost reductions may not be fulfilled by time of digivolving.
            .Any(ability =>
            {
                var valueFunc = abilityService.GetValue(ability);
                if (valueFunc is null)
                {
                    return false;
                }
                
                var cost = valueFunc(ability.AbilityIdentifier, card.GlobalId, character.CharacterIdentifier, cardController, null);
                return gameStateService.CanPayCost(cardController, cost);
            });

        return digivolutionConditions;
    }

    public bool DigivolveCard(GameCharacter character, GameCard card, RegisteredAbility digivolveCondition, Player reasonPlayer, bool? ignoreMemoryCost = false)
    {
        var reasonAbility = abilityService.GetCurrentActivatingAbility();
        var digivolveMemoryFunc = abilityService.GetValue(digivolveCondition);
        if (digivolveMemoryFunc is null)
        {
            return false;
        }
        
        var baseMemoryCost = digivolveMemoryFunc(
            digivolveCondition.AbilityIdentifier,
            card.GlobalId,
            character.CharacterIdentifier,
            null,
            null);

        // TODO: Trigger immediate effects.

        // TODO: Resolve immediate effects.
        
        if (ignoreMemoryCost != true && !gameStateService.PayCost(reasonPlayer, Math.Max(0, baseMemoryCost)))
        {
            // Because the cost was not successfully paid, cancel the entire action and do not digivolve the card.
            return false;
        }
        
        // If the digivolution requires extra operations to complete, perform those now. Examples, include App Fusion and Burst Digivolution.
        var operation = abilityService.GetOperation(digivolveCondition);
        if (operation is not null
            && operation(digivolveCondition.AbilityIdentifier, reasonPlayer, [card.GlobalId], [character.CharacterIdentifier], null, null, null) == 0)
        {
            // If the operation resolved to 0, then the operation has determined that the digivolution needs to be cancelled prematurely.
            return false;
        }

        // Move the cards in the character's stack, if it didn't happen treat it as no digivolution has happened.
        var digivolved = moveZoneService.DigivolveCharacter(character, card);
        if (!digivolved)
        {
            return false;
        }

        // Trigger on play abilities.
        var digivolveEventReason = Reason.Digivolve | GetEventReasonForAbility(digivolveCondition);

        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Digivolved,
            ReasonAbility = digivolveCondition.AbilityIdentifier,
            ReasonPlayer = reasonAbility is null ? reasonPlayer : null, // If the reason ability is populated let the ability service determine the reason player.
            TargetPlayer = queryCharacterService.GetController(character),
            TargetCards = [card.GlobalId],
            TargetCharacters = [character.CharacterIdentifier],
            EventReason = digivolveEventReason
        });
        return true;
    }
    
    public int PlayCards(IEnumerable<GameCard> gameCards, Player reasonPlayer, Player playToField, Location? location = null, bool? ignoreMemoryCost = false)
    {
        var reasonAbility = abilityService.GetCurrentActivatingAbility();
        var successfulPlays = 0;
        var targets = new List<GameCharacterId>();
        var playableCards = gameCards.Where(queryCardService.CardIsPlayable);
        if (!playableCards.Any())
        {
            return 0;
        }

        var totalMemoryCost = playableCards.Sum(c => queryCardService.GetCardPlayCost(c) ?? 0);

        // TODO: Trigger immediate effects.

        // TODO: Resolve immediate effects.

        // TODO: Perform DigiXros and/or Assembly to reduce play cost.

        // Pay memory cost, if the memory cost is not ignored.
        if (ignoreMemoryCost != true && !gameStateService.PayCost(reasonPlayer, Math.Max(0, totalMemoryCost)))
        {
            // Because the cost was not successfully paid, cancel the entire action and do not play any cards.
            return 0;
        }

        // Create new field characters.
        foreach (var gameCard in playableCards)
        {
            // Check that no effects are currently preventing playing of this card.
            
            // Play the card to a location.
            var character = moveZoneService.CreateCharacter(gameCard, reasonPlayer, location ?? Location.BattleArea)
                ?? throw new InvalidOperationException($"Failed to create character from card {gameCard.GlobalId}.");

            // Increment the cards played by this action.
            targets.Add(character.CharacterIdentifier);
            successfulPlays++;
        }

        // Trigger on play abilities.
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Played,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonAbility is null ? reasonPlayer : null, // If the reason ability is populated let the ability service determine the reason player.
            TargetPlayer = playToField,
            TargetCards = gameCards.Select(c => c.GlobalId),
            TargetCharacters = targets,
            EventReason = GetEventReasonForAbility(reasonAbility)
        });

        return successfulPlays;
    }

    private Reason GetEventReasonForAbility(RegisteredAbility? reasonAbility)
    {
        // If there is no ability specified, default to Rule to preserve existing behaviour.
        // Some callers may return a default/empty AbilityId (struct default) which has an underlying Guid.Empty.
        // Treat such values as "no ability" as well.
        if (reasonAbility is null)
        {
            return Reason.Rule;
        }

        var modifier = abilityService.GetAbilityTypeModifier(reasonAbility);
        return (modifier & AbilityTypeModifier.Rule) > 0 ? Reason.Rule : Reason.Effect;
    }
}
