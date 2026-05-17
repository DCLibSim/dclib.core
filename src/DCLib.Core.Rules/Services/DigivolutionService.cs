namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Services.CardService;
using Abstractions.Services.ICharacterService;
using Abstractions.Types;
using Repositories.AbilityRepository;
using Repositories.GameStateRepository;

internal sealed class DigivolutionService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly ICardService cardService;
    private readonly ICharacterService characterService;
    private readonly IGameStateRepository gameStateRepository;

    public DigivolutionService(
        IAbilityRepository abilityRepository,
        ICardService cardService,
        ICharacterService characterService,
        IGameStateRepository gameStateRepository)
    {
        this.abilityRepository = abilityRepository;
        this.cardService = cardService;
        this.characterService = characterService;
        this.gameStateRepository = gameStateRepository;
    }
    
    public bool CanDigivolve(GameCardId cardId, GameCharacterId characterId, AbilityId? reasonAbility)
    {
        var cardCanDigivolve = cardService.CardIsDigivolveable(cardId);
        var characterCanDigivolve = characterService.IsDigivolveable(characterId);
        if (cardCanDigivolve == false || characterCanDigivolve == false)
        {
            return false;
        }
        
        var cardController = cardService.GetController(cardId);
        
        // Check if the card has the ability to override its own digivolution requirement(s).
        var ignoreDigivolutionRequirements = cardService.GetContinuousAbilitiesWithAppliedEffect(cardId, AppliedEffect.DigivolveRequirementIgnore)
            .Select(abilityId => abilityRepository.GetRegisteredAbilityById(abilityId)!)
            .Any(ability => ability.Target(
                ability.AbilityIdentifier,
                cardId,
                characterId,
                cardController,
                reasonAbility));
        
        // Get the (active) digivolution conditions belonging to the card.
        var digivolutionConditions = cardService.GetDigivolutionConditions(cardId)
            .Select(abilityId => abilityRepository.GetRegisteredAbilityById(abilityId)!)
            // Check that the digivolution condition is fulfilled. Digivolution condition abilities have targets, such conditions should be fulfilled in the Target.
            // If it's possible to ignore a digivolution condition, we can skip the target check.
            .Where(ability => ignoreDigivolutionRequirements || ability.Target(
                ability.AbilityIdentifier,
                cardId,
                characterId,
                cardController,
                reasonAbility))
            // TODO: Checking cost needs to also handle conditional checking of cost reductions, even if some cost reductions may not be fulfilled by time of digivolving.
            .Any(ability => gameStateRepository.CanPayCost(cardController, ability.Value!()));

        return digivolutionConditions;
    }
}