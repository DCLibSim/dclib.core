namespace DCLib.Core.Rules.Services;

using Ability;
using System;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.CardService;
using Abstractions.Services.CharacterService;
using Abstractions.Services.GameStateService;
using Abstractions.Types;

/// <summary>
/// Service for gameplay actions that involve orchestrating multiple services.
/// </summary>
internal sealed class GameplayService
{
    private readonly ICardService cardService;
    private readonly ICharacterService characterService;
    private readonly IGameStateService gameStateService;
    private readonly AbilityService abilityService;

    public GameplayService(
        ICardService cardService,
        ICharacterService characterService,
        IGameStateService gameStateService,
        AbilityService abilityService)
    {
        this.cardService = cardService;
        this.characterService = characterService;
        this.gameStateService = gameStateService;
        this.abilityService = abilityService;
    }
    
    public bool CanDigivolveAnyCondition(GameCardId cardId, GameCharacterId characterId, AbilityId? reasonAbility, Reason reasonModifier = Reason.None)
    {
        var cardCanDigivolve = cardService.CardIsDigivolveable(cardId);
        var characterCanDigivolve = characterService.IsDigivolveable(characterId);
        if (!cardCanDigivolve || characterCanDigivolve == false)
        {
            return false;
        }
        
        var cardController = cardService.GetController(cardId);
        
        // Check if the card has the ability to override its own digivolution requirement(s).
        var ignoreDigivolutionRequirements = cardService.GetContinuousAbilitiesWithAppliedEffect(cardId, AppliedEffect.DigivolveRequirementIgnore)
            .Any(ability => abilityService.GetTarget(ability)(
                ability,
                cardId,
                characterId,
                cardController,
                reasonAbility));
        
        // Get the (active) digivolution conditions belonging to the card.
        var digivolutionConditions = cardService.GetDigivolutionConditions(cardId, reasonModifier)
            // Check that the digivolution condition is fulfilled. Digivolution condition abilities have targets, such conditions should be fulfilled in the Target.
            // If it's possible to ignore a digivolution condition, we can skip the target check.
            .Where(ability => ignoreDigivolutionRequirements || abilityService.GetTarget(ability)(
                ability,
                cardId,
                characterId,
                cardController,
                reasonAbility))
            // TODO: Checking cost needs to also handle conditional checking of cost reductions, even if some cost reductions may not be fulfilled by time of digivolving.
            .Any(ability =>
            {
                var valueFunc = abilityService.GetValue(ability);
                if (valueFunc is null)
                {
                    return false;
                }
                
                var cost = valueFunc(ability);
                return gameStateService.CanPayCost(cardController, cost);
            });

        return digivolutionConditions;
    }

    public bool DigivolveCard(GameCharacterId character, GameCardId card, AbilityId digivolveCondition, Player reasonPlayer, bool? ignoreMemoryCost = false)
    {
        var reasonAbility = abilityService.GetCurrentActivatingAbility();
        var digivolveMemoryFunc = abilityService.GetValue(digivolveCondition);
        if (digivolveMemoryFunc is null)
        {
            return false;
        }
        
        var baseMemoryCost = digivolveMemoryFunc(digivolveCondition);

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
            && operation(digivolveCondition, reasonPlayer, [card], [character], null, null, null) == 0)
        {
            // If the operation resolved to 0, then the operation has determined that the digivolution needs to be cancelled prematurely.
            return false;
        }

        // Move the cards in the character's stack, if it didn't happen treat it as no digivolution has happened.
        var digivolved = characterService.DigivolveCharacter(character, card, reasonPlayer);
        if (!digivolved)
        {
            return false;
        }

        // Trigger on play abilities.
        var digivolveEventReason = Reason.Digivolve | GetEventReasonForAbility(digivolveCondition);

        abilityService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Digivolved,
            ReasonAbility = digivolveCondition,
            ReasonPlayer = reasonAbility is null ? reasonPlayer : null, // If the reason ability is populated let the ability service determine the reason player.
            TargetPlayer = characterService.GetController(character),
            TargetCards = [card],
            TargetCharacters = [character],
            EventReason = digivolveEventReason
        });
        return true;
    }
    
    public int PlayCards(IEnumerable<GameCardId> gameCardIds, Player reasonPlayer, Player playToField, Location? location = null, bool? ignoreMemoryCost = false)
    {
        var reasonAbility = abilityService.GetCurrentActivatingAbility();
        var successfulPlays = 0;
        var targets = new List<GameCharacterId>();

        var totalMemoryCost = gameCardIds.Sum(cardService.GetCardMemoryCost);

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
        foreach (var gameCard in gameCardIds)
        {
            // Check that no effects are currently preventing playing of this card.
            
            // Play the card to a location.
            var characterId = characterService.PlayCharacter(reasonPlayer, gameCard, location ?? Location.BattleArea);

            // Increment the cards played by this action.
            targets.Add(characterId);
            successfulPlays++;
        }

        // Trigger on play abilities.
        abilityService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Played,
            ReasonAbility = reasonAbility,
            ReasonPlayer = reasonAbility is null ? reasonPlayer : null, // If the reason ability is populated let the ability service determine the reason player.
            TargetPlayer = playToField,
            TargetCards = gameCardIds,
            TargetCharacters = targets,
            EventReason = GetEventReasonForAbility(reasonAbility)
        });

        return successfulPlays;
    }

    private Reason GetEventReasonForAbility(AbilityId? reasonAbility)
    {
        // If there is no ability specified, default to Rule to preserve existing behaviour.
        // Some callers may return a default/empty AbilityId (struct default) which has an underlying Guid.Empty.
        // Treat such values as "no ability" as well.
        if (!reasonAbility.HasValue || reasonAbility.Value == Guid.Empty)
        {
            return Reason.Rule;
        }

        var modifier = abilityService.GetAbilityTypeModifier(reasonAbility.Value);
        return (modifier & AbilityTypeModifier.Rule) > 0 ? Reason.Rule : Reason.Effect;
    }
}

