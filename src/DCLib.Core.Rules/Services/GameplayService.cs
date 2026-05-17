namespace DCLib.Core.Rules.Services;

using Ability;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.CardService;
using Abstractions.Services.GameStateService;
using Abstractions.Services.ICharacterService;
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
    
    public bool CanDigivolve(GameCardId cardId, GameCharacterId characterId, AbilityId? reasonAbility)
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
        var digivolutionConditions = cardService.GetDigivolutionConditions(cardId)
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
                
                return gameStateService.PayCost(cardController, valueFunc(ability));
            });

        return digivolutionConditions;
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
        if (ignoreMemoryCost != true && !gameStateService.PayCost(reasonPlayer, -Math.Max(0, totalMemoryCost)))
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
        });

        return successfulPlays;
    }
}
