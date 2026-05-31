namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.DigivolutionService;
using Abstractions.Types;
using Repositories.AbilityRepository;
using Repositories.GameFieldRepository;

internal sealed class DigivolutionService : IDigivolutionService
{
    private readonly IAbilityService abilityService;
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameFieldRepository fieldRepository;

    public DigivolutionService(
        IAbilityService abilityService,
        IAbilityRepository abilityRepository,
        IGameFieldRepository fieldRepository)
    {
        this.abilityService = abilityService;
        this.abilityRepository = abilityRepository;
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
        
        // TODO: Temporarily, always return true as the condition for it to not be digivolveable is that it has an effect that prevents it from digivolving,
        // and we haven't implemented any such effects yet.
        return true;
    }

    public IList<AbilityId> GetDigivolutionConditions(GameCardId gameCardId, Reason reasonModifier = Reason.None, GameCharacterId? characterId = null, AbilityId? reasonAbilityId = null)
    {
        return abilityRepository.GetDigivolutionAbilities()
            // Check that the digivolution ability is applied to the card.
            .Where(ability => ability.Handler.Match(
                c => c == gameCardId,
                _ => false,
                _ => false))
            // Check that its digivolution condition is fulfilled. Digivolution abilities have targets that determine valid source characters.
            .Where(ability => ability.Condition(
                ability.AbilityIdentifier,
                fieldRepository.GetCardController(gameCardId) ?? throw new NullReferenceException($"Game Card Id: {gameCardId} does not exist."),
                [],
                [],
                null,
                null,
                reasonAbilityId,
                null))
            // Check that a digivolution ability is of a particular reason modifier. Used for checking digivolution overrides like App Fuse, DNA Digivolution, and Burst Digivolve.
            // Normal Digivolution is also its own separate reason from Reason.None.
            .Where(ability => reasonModifier == Reason.None || (ability.ReasonModifier & (ulong) reasonModifier) > 0)
            // Check that the character is undefined, or that the condition can digivolve from the character.
            .Where(ability => characterId is null || ConditionCanDigivolveFromCharacter(ability.AbilityIdentifier, gameCardId, characterId.Value, reasonAbilityId))
            // Select only the ability id.
            .Select(ability => ability.AbilityIdentifier)
            .ToList();
    }

    public bool ConditionCanDigivolveFromCharacter(AbilityId digivolveConId, GameCardId cardId, GameCharacterId characterId, AbilityId? reasonAbilityId = null)
    {
        var digivolveCon = abilityRepository.GetAbilityById(digivolveConId)!;
        
        // Check that the character can digivolve at all, and does not have an effect applied that prevents it from digivolving.
        // This is done by removing the card from the parameters.
        if (!CharacterIsDigivolveable(characterId, (digivolveCon.ReasonModifier as Reason?) ?? Reason.None, null, reasonAbilityId))
        {
            return false;
        }
        
        // Check that the digivolution condition is fulfilled. Digivolution condition abilities have targets, such conditions should be fulfilled in the Target.
        // If it's possible to ignore a digivolution condition, we can skip the target check.
        return digivolveCon.Target(digivolveConId, cardId, characterId, fieldRepository.GetCardController(cardId)!, reasonAbilityId);
    }
}