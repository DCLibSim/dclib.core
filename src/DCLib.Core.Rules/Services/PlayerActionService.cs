namespace DCLib.Core.Rules.Services;

using System.Threading.Tasks;
using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.CardService;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Services.ICharacterService;
using Abstractions.Types;

/// <summary>
/// Defines the actions a player can do explicitly.
/// </summary>
internal sealed class PlayerActionService
{
    private readonly IAbilityService abilityService;
    private readonly IAbilityStackService abilityStackService;
    private readonly ICardService cardService;
    private readonly ICharacterService characterService;
    private readonly GameStateService gameStateService;
    private readonly GameplayService gameplayService;

    public PlayerActionService(
        IAbilityService abilityService,
        IAbilityStackService abilityStackService,
        ICardService cardService,
        ICharacterService characterService,
        GameStateService gameStateService,
        GameplayService gameplayService)
    {
        this.abilityService = abilityService;
        this.abilityStackService = abilityStackService;
        this.cardService = cardService;
        this.characterService = characterService;
        this.gameStateService = gameStateService;
        this.gameplayService = gameplayService;
    }

    public bool ActivateAbility(AbilityId abilityId)
    {
        // Check if it's an immediate ability that can be activated in the immediate trigger cluster.

        // Activate the ability.
        var result = abilityService.ActivateAbility(abilityId);
        abilityStackService.AddTriggerClusterToAbilityStack();

        return result;
    }

    public bool ActivateTriggeredAbility(AbilityId abilityId)
    {
        var result = abilityStackService.ActivateTriggeredAbility(abilityId);
        abilityStackService.AddTriggerClusterToAbilityStack();

        return result;
    }

    public IEnumerable<AbilityId> GetAbilitiesToActivate()
    {
        return abilityStackService.GetTriggeredAbilitiesToActivate().Abilities;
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
            filter: (c, _) => characterService.IsDigivolveable(c) == true,
            referencePlayer: player,
            locationSelf: Location.BattleArea | Location.BreedingArea,
            locationOpponent: Location.Unknown,
            exclude: null);
        var cardsCanDigivolve = gameStateService.GetMatchingCards(
            filter: (c, _) => cardService.CardIsDigivolveable(c),
            referencePlayer: player,
            locationSelf: Location.Hand,
            locationOpponent: Location.Unknown,
            exclude: null)
            .SelectMany(c => charactersCanDigivolve
                .Where(ch => gameplayService.CanDigivolve(c, ch, null))
                .Select(ch => (Card: c, Character: ch)));
        var digivolveableCards = cardsCanDigivolve.Select(cch => new DigivolveCardAction(cch.Card, cch.Character)); 
        
        return [..playableCards, ..digivolveableCards];
    }

    public async Task<bool> DigivolveCard(Player actionPlayer, GameCardId gameCardId)
    {
        
    }

    public bool PlayCard(Player actionPlayer, GameCardId gameCardId)
    {
        var result = gameplayService.PlayCards([gameCardId], actionPlayer, actionPlayer);

        abilityStackService.AddTriggerClusterToAbilityStack();

        return result > 0;
    }
}