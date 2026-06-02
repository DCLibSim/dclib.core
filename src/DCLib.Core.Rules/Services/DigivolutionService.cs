namespace DCLib.Core.Rules.Services;

using Ability;
using Abstractions.Models;
using Abstractions.Services.DigivolutionService;
using Abstractions.Types;
using EntityServices;
using Repositories.AbilityRepository;
using Repositories.GameFieldRepository;

internal sealed class DigivolutionService : IDigivolutionService
{
    private readonly IAbilityContextService abilityContextService;
    private readonly IAbilityRepository abilityRepository;
    private readonly IContinuousAbilityService continuousAbilityService;
    private readonly IGameFieldRepository fieldRepository;

    public DigivolutionService(
        IAbilityContextService abilityContextService,
        IAbilityRepository abilityRepository,
        IContinuousAbilityService continuousAbilityService,
        IGameFieldRepository fieldRepository)
    {
        this.abilityContextService = abilityContextService;
        this.abilityRepository = abilityRepository;
        this.continuousAbilityService = continuousAbilityService;
        this.fieldRepository = fieldRepository;
    }

    public bool CardIsDigivolveable(GameCardId cardId, Reason reasonModifier = Reason.None, GameCharacterId? character = null, AbilityId? reasonAbilityId = null)
    {
        var digivolveConditions = GetDigivolutionConditions(cardId, reasonModifier);
        
        // If a character is not provided, we only check that there are digivolution conditions for the card.
        if (character is null)
        {
            return digivolveConditions.Count > 0;
        }
        
        // If a character is provided, we check that the character meets the digivolution conditions for the card.
        return digivolveConditions.Any(aId => ConditionCanDigivolveFromCharacter(aId, cardId, character.Value, reasonAbilityId));
    }

    public bool CharacterIsDigivolveable(GameCharacterId characterId, Reason reasonModifier = Reason.None, GameCardId? cardId = null, AbilityId? reasonAbilityId = null)
    {
        if (cardId is not null)
        {
            return CardIsDigivolveable(cardId.Value, reasonModifier, characterId, reasonAbilityId);
        }
        
        // Check that there are no continuous abilities applied to the character that prevent it from digivolving.
        return !continuousAbilityService.GetAppliedEffectsForCharacter(characterId, AppliedEffect.CannotDigivolve)
            .Any(CannotDigivolve);
        
        bool CannotDigivolve(AbilityId ignoreAbilityId)
        {
            var ignoreAbility = abilityRepository.GetAbilityById(ignoreAbilityId);
            if (ignoreAbility?.Value is null)
            {
                return false;
            }

            // Provide null for all target parameters, as we're only checking if the character can digivolve at all, not checking if it can ignore a specific
            // digivolution condition.
            // This method is only called when cardId is null, meaning we will not know what digivolution condition we are meant to meet.
            return ignoreAbility.Value(ignoreAbilityId, null, null, null, null) > 0;
        }
    }

    public IList<AbilityId> GetDigivolutionConditions(
        GameCardId gameCardId,
        Reason reasonModifier = Reason.None,
        GameCharacterId? characterId = null,
        AbilityId? reasonAbilityId = null)
    {
        return abilityRepository.GetDigivolutionAbilities()
            // Check that the digivolution ability is applied to the card.
            .Where(ability => abilityContextService.GetHandler(ability).Match(
                c => c == gameCardId,
                _ => false,
                _ => false))
            // Check that a digivolution ability is of a particular reason modifier. Used for checking digivolution overrides like App Fuse, DNA Digivolution, and Burst Digivolve.
            // Normal Digivolution is also its own separate reason from Reason.None.
            .Where(ability => reasonModifier == Reason.None || (ability.ReasonModifier & (ulong) reasonModifier) > 0)
            // While generally digivolution abilities should not have locations, and should be usable in all locations.
            // If a location exists, we should check against it.
            .Where(abilityContextService.IsHandlerInLocation)
            // Check that the digivolution ability's conditions are satisfied in the current game state.
            .Where(ability => abilityContextService.IsSatisfyCondition(ability))
            // Check that the character is undefined, or that the condition can digivolve from the character.
            .Where(ability => characterId is null || ConditionCanDigivolveFromCharacter(ability.AbilityIdentifier, gameCardId, characterId.Value, reasonAbilityId))
            // Select only the ability id.
            .Select(ability => ability.AbilityIdentifier)
            .ToList();
    }

    public bool ConditionCanDigivolveFromCharacter(AbilityId digivolveConId, GameCardId cardId, GameCharacterId characterId, AbilityId? reasonAbilityId = null)
    {
        var digivolveCon = abilityRepository.GetRegisteredAbilityById(digivolveConId)!;
        
        // Check that the digivolution conditions are met, such that the card is in the correct location and the board state is satisfied.
        if (!abilityContextService.IsHandlerInLocation(digivolveCon) || !abilityContextService.IsSatisfyCondition(digivolveCon))
        {
            return false;
        }
        
        // Check that the character can digivolve at all, and does not have an effect applied that prevents it from digivolving.
        // This is done by removing the card from the parameters.
        if (continuousAbilityService.GetAppliedEffectsForCharacter(characterId, AppliedEffect.CannotDigivolve)
            .Any(CannotDigivolve))
        {
            return false;
        }
        
        // Check if the card is affected by a continuous ability that allows it to ignore conditions.
        if (continuousAbilityService.GetAppliedEffectsForCard(cardId, AppliedEffect.DigivolveRequirementIgnore)
            .Any(CanIgnoreDigivolutionCondition))
        {
            return true;
        }
        
        // Check that the digivolution condition is fulfilled. Digivolution condition abilities have targets, such conditions should be fulfilled in the Target.
        // If it's possible to ignore a digivolution condition, we can skip the target check.
        return digivolveCon.Target(digivolveConId, cardId, characterId, fieldRepository.GetCardController(cardId)!, reasonAbilityId);

        bool CanIgnoreDigivolutionCondition(AbilityId ignoreAbilityId)
        {
            // Checks if a continuous ability that ignores digivolution conditions would apply for this specific digivolution condition.
            var ignoreAbility = abilityRepository.GetAbilityById(ignoreAbilityId);
            if (ignoreAbility?.Value is null)
            {
                return false;
            }

            return ignoreAbility.Value(ignoreAbilityId, cardId, characterId, null, digivolveConId) > 0;
        }
        
        bool CannotDigivolve(AbilityId ignoreAbilityId)
        {
            // Checks if a continuous ability that prevents digivolution would apply for this specific digivolution condition.
            var ignoreAbility = abilityRepository.GetAbilityById(ignoreAbilityId);
            if (ignoreAbility?.Value is null)
            {
                return false;
            }

            return ignoreAbility.Value(ignoreAbilityId, cardId, characterId, null, digivolveConId) > 0;
        }
    }
}