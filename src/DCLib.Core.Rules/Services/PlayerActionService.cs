namespace DCLib.Core.Rules.Services;

using System.Threading.Tasks;
using Ability;
using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.CardService;
using Abstractions.Services.CharacterService;
using Abstractions.Services.DigivolutionService;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using StateServices;

/// <summary>
/// Defines the actions a player can do explicitly.
/// </summary>
internal sealed class PlayerActionService
{
    private readonly IAbilityService abilityService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;
    private readonly ICardService cardService;
    private readonly ICharacterService characterService;
    private readonly IDigivolutionService digivolutionService;
    private readonly IGameStateService gameStateService;
    private readonly IManualAbilityService manualAbilityService;
    private readonly GameplayService gameplayService;

    public PlayerActionService(
        IAbilityService abilityService,
        ITriggeredAbilityStackService triggeredAbilityStackService,
        ICardService cardService,
        ICharacterService characterService,
        IDigivolutionService digivolutionService,
        IGameStateService gameStateService,
        IManualAbilityService manualAbilityService,
        GameplayService gameplayService)
    {
        this.abilityService = abilityService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
        this.cardService = cardService;
        this.characterService = characterService;
        this.digivolutionService = digivolutionService;
        this.gameStateService = gameStateService;
        this.manualAbilityService = manualAbilityService;
        this.gameplayService = gameplayService;
    }

    public bool ActivateManualAbility(AbilityId abilityId)
    {
        var result = abilityService.ActivateAbility(abilityId);
        
        // TODO: Add Rules processing check step here, for 0 DP deletion, extra link removal, and etc.
        
        // Trigger abilities that were triggered by the activated ability.
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        return result;
    }

    public bool ActivateTriggeredAbility(AbilityId abilityId)
    {
        // If an ability was successfully removed from the triggered ability stack, activate the ability.
        var result = triggeredAbilityStackService.RemoveTriggeredAbilityFromStack(abilityId);
        if (result)
        {
            abilityService.ActivateAbility(abilityId);
        }
        
        // TODO: Add Rules processing check step here, for 0 DP deletion, extra link removal, and etc.
        
        // Trigger the abilities that may have been triggered from the activation of the ability (e.g. on play, on digivolution, etc).
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        return result;
    }

    public IEnumerable<AbilityId> GetAbilitiesToActivate()
    {
        return triggeredAbilityStackService.GetTriggeredAbilitiesToActivate().Abilities;
    }

    internal async Task<IEnumerable<IGameStateAction>> GetOpenGameActions(Player player)
    {
        // Get list of cards that can currently be played from hand.
        var cardsToPlay = gameStateService.GetMatchingCards(
            filter: (c, _) => cardService.CardIsPlayable(c),
            referencePlayer: player,
            locationSelf: Location.Hand,
            locationOpponent: Location.Unknown,
            exclude: null);
        var playableCards = cardsToPlay.Select(c => new PlayCardAction(c));

        // Get list of cards that can currently be digivolved into based on the existing field.
        var charactersCanDigivolve = gameStateService.GetMatchingCharacters(
            filter: (c, _) => digivolutionService.CharacterIsDigivolveable(c),
            referencePlayer: player,
            locationSelf: Location.BattleArea | Location.BreedingArea,
            locationOpponent: Location.Unknown,
            exclude: null);
        var cardsCanDigivolve = gameStateService.GetMatchingCards(
            filter: (c, _) => digivolutionService.CardIsDigivolveable(c),
            referencePlayer: player,
            locationSelf: Location.Hand,
            locationOpponent: Location.Unknown,
            exclude: null)
            .SelectMany(c => charactersCanDigivolve
                .Where(ch => gameplayService.CanDigivolveAnyCondition(c, ch, null))
                .Select(ch => (Card: c, Character: ch)));
        var digivolveableCards = cardsCanDigivolve.Select(cch => new DigivolveCardAction(cch.Card, cch.Character)); 
        
        // Get list of abilities that can be activated in the main phase.
        var manualAbilities = manualAbilityService.GetActiveManualAbilities(player);
        var manualAbiilityActions = manualAbilities.Select(a => new ActivateAbilityAction(a));
        
        return [new PassTurnAction(), ..playableCards, ..digivolveableCards, ..manualAbiilityActions];
    }

    public bool DigivolveCard(Player actionPlayer, GameCardId gameCardId, AbilityId digivolutionCondition, GameCharacterId characterId)
    {
        var success = gameplayService.DigivolveCard(characterId, gameCardId, digivolutionCondition, actionPlayer, false);
        
        // Set abilities to 'pending activation' that triggered from the digivolution.
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        return success;
    }

    public void PassTurn(Player turnPlayer)
    {
        gameStateService.SetMemory(turnPlayer, -3);
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
    }

    public bool PlayCard(Player actionPlayer, GameCardId gameCardId)
    {
        var result = gameplayService.PlayCards([gameCardId], actionPlayer, actionPlayer);

        // Set abilities to 'pending activation' that triggered from playing the card(s).
        triggeredAbilityStackService.AddTriggerClusterToAbilityStack();
        return result > 0;
    }
}