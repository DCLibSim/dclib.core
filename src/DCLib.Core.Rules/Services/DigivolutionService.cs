namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Types;
using FieldQueryUtilities;
using Models;
using Repositories.AbilityRepository;
using Repositories.GameFieldRepository;
using StateServices;

internal sealed class DigivolutionService : IDigivolutionService
{
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IAbilityRepository abilityRepository;
    private readonly IAppliedEffectService appliedEffectService;
    private readonly IGameFieldRepository fieldRepository;

    public DigivolutionService(
        IQueryAbilityService queryAbilityService,
        IAbilityRepository abilityRepository,
        IAppliedEffectService appliedEffectService,
        IGameFieldRepository fieldRepository)
    {
        this.queryAbilityService = queryAbilityService;
        this.abilityRepository = abilityRepository;
        this.appliedEffectService = appliedEffectService;
        this.fieldRepository = fieldRepository;
    }

    public bool CardIsDigivolveable(GameCard card, Reason reasonModifier = Reason.None, GameCharacter? character = null, RegisteredAbility? reasonAbility = null)
    {
        var digivolveConditions = GetDigivolutionConditions(card, reasonModifier, character, reasonAbility);
        
        // If a character is not provided, we only check that there are digivolution conditions for the card.
        if (character is null)
        {
            return digivolveConditions.Count > 0;
        }
        
        // If a character is provided, we check that the character meets the digivolution conditions for the card.
        return digivolveConditions.Any(condition => ConditionCanDigivolveFromCharacter(condition, card, character, reasonAbility));
    }

    public bool CharacterIsDigivolveable(GameCharacter character, Reason reasonModifier = Reason.None, GameCard? card = null, RegisteredAbility? reasonAbility = null)
    {
        if (card is not null)
        {
            return CardIsDigivolveable(card, reasonModifier, character, reasonAbility);
        }
        
        // Check that there are no continuous abilities applied to the character that prevent it from digivolving.
        return !appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier, AppliedEffect.CannotDigivolve)
            .Any(CannotDigivolve);
        
        static bool CannotDigivolve(RegisteredAbility ignoreAbility)
        {
            if (ignoreAbility.Value is null)
            {
                return false;
            }

            // Provide null for all target parameters, as we're only checking if the character can digivolve at all, not checking if it can ignore a specific
            // digivolution condition.
            // This method is only called when cardId is null, meaning we will not know what digivolution condition we are meant to meet.
            return ignoreAbility.Value(ignoreAbility.AbilityIdentifier, null, null, null, null) > 0;
        }
    }

    public IList<RegisteredAbility> GetDigivolutionConditions(
        GameCard gameCard,
        Reason reasonModifier = Reason.None,
        GameCharacter? character = null,
        RegisteredAbility? reasonAbility = null)
    {
        return abilityRepository.GetDigivolutionAbilities()
            // Check that the digivolution ability is applied to the card.
            .Where(ability => queryAbilityService.GetHandler(ability).Match(
                c => c == gameCard.GlobalId,
                _ => false,
                _ => false))
            // Check that a digivolution ability is of a particular reason modifier. Used for checking digivolution overrides like App Fuse, DNA Digivolution, and Burst Digivolve.
            // Normal Digivolution is also its own separate reason from Reason.None.
            .Where(ability => reasonModifier == Reason.None || (ability.ReasonModifier & (ulong) reasonModifier) > 0)
            // While generally digivolution abilities should not have locations, and should be usable in all locations.
            // If a location exists, we should check against it.
            .Where(queryAbilityService.IsHandlerInLocation)
            // Check that the digivolution ability's conditions are satisfied in the current game state.
            .Where(ability => queryAbilityService.IsSatisfyCondition(ability))
            // Check that the character is undefined, or that the condition can digivolve from the character.
            .Where(ability => character is null || ConditionCanDigivolveFromCharacter(ability, gameCard, character, reasonAbility))
            .ToList();
    }

    public bool ConditionCanDigivolveFromCharacter(RegisteredAbility digivolveCon, GameCard card, GameCharacter character, RegisteredAbility? reasonAbility = null)
    {
        // Check that the digivolution conditions are met, such that the card is in the correct location and the board state is satisfied.
        if (!queryAbilityService.IsHandlerInLocation(digivolveCon) || !queryAbilityService.IsSatisfyCondition(digivolveCon))
        {
            return false;
        }
        
        // Check that the character can digivolve at all, and does not have an effect applied that prevents it from digivolving.
        // This is done by removing the card from the parameters.
        if (appliedEffectService.GetAppliedEffectsForCharacter(character.CharacterIdentifier, AppliedEffect.CannotDigivolve)
            .Any(CannotDigivolve))
        {
            return false;
        }
        
        // Check if the card is affected by a continuous ability that allows it to ignore conditions.
        if (appliedEffectService.GetAppliedEffectsForCard(card.GlobalId, AppliedEffect.DigivolveRequirementIgnore)
            .Any(CanIgnoreDigivolutionCondition))
        {
            return true;
        }
        
        // Check that the digivolution condition is fulfilled. Digivolution condition abilities have targets, such conditions should be fulfilled in the Target.
        // If it's possible to ignore a digivolution condition, we can skip the target check.
        return digivolveCon.Target(digivolveCon.AbilityIdentifier, card.GlobalId, character.CharacterIdentifier,
            fieldRepository.GetCardController(card.GlobalId)!, reasonAbility?.AbilityIdentifier);

        bool CanIgnoreDigivolutionCondition(RegisteredAbility ignoreAbility)
        {
            // Checks if a continuous ability that ignores digivolution conditions would apply for this specific digivolution condition.
            if (ignoreAbility.Value is null)
            {
                return false;
            }

            return ignoreAbility.Value(ignoreAbility.AbilityIdentifier, card.GlobalId, character.CharacterIdentifier, null, digivolveCon.AbilityIdentifier) > 0;
        }
        
        bool CannotDigivolve(RegisteredAbility ignoreAbility)
        {
            // Checks if a continuous ability that prevents digivolution would apply for this specific digivolution condition.
            if (ignoreAbility.Value is null)
            {
                return false;
            }

            return ignoreAbility.Value(ignoreAbility.AbilityIdentifier, card.GlobalId, character.CharacterIdentifier, null, digivolveCon.AbilityIdentifier) > 0;
        }
    }
}