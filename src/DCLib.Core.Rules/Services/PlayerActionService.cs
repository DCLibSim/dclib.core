namespace DCLib.Core.Rules.Services;

using System.Threading.Tasks;
using Ability;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Types;
using Models;
using QueryServices.Cards;
using QueryServices.Field;
using StateServices;

/// <summary>
/// Defines the actions a player can do explicitly.
/// </summary>
internal sealed class PlayerActionService
{
    private readonly IAbilityService abilityService;
    private readonly AttackService attackService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;
    private readonly IQueryCardService queryCardService;
    private readonly IDigivolutionService digivolutionService;
    private readonly IGameStateService gameStateService;
    private readonly IManualAbilityService manualAbilityService;
    private readonly GameplayService gameplayService;
    private readonly QueryFieldService queryFieldService;
    
    public PlayerActionService(
        IAbilityService abilityService,
        AttackService attackService,
        ITriggeredAbilityStackService triggeredAbilityStackService,
        IQueryCardService queryCardService,
        IDigivolutionService digivolutionService,
        IGameStateService gameStateService,
        IManualAbilityService manualAbilityService,
        GameplayService gameplayService,
        QueryFieldService queryFieldService)
    {
        this.abilityService = abilityService;
        this.attackService = attackService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
        this.queryCardService = queryCardService;
        this.digivolutionService = digivolutionService;
        this.gameStateService = gameStateService;
        this.manualAbilityService = manualAbilityService;
        this.gameplayService = gameplayService;
        this.queryFieldService = queryFieldService;
    }

    public bool ActivateManualAbility(RegisteredAbility ability)
    {
        var result = abilityService.ActivateAbility(ability);
        return result;
    }

    public bool ActivateTriggeredAbility(AbilityId abilityId)
    {
        // If an ability was successfully removed from the triggered ability stack, activate the ability.
        var ability = abilityService.GetAbilityById(abilityId);
        var result = triggeredAbilityStackService.RemoveTriggeredAbilityFromStack(ability);
        if (result && ability is RegisteredAbility registeredAbility)
        {
            abilityService.ActivateAbility(registeredAbility);
        }
        
        return result;
    }

    public void DeclareAttack(Player turnPlayer, GameCharacter attacker, GameCharacter? attackTarget)
    {
        var result = attackTarget is not null
            ? attackService.DeclareAttackOnCharacter(attacker, attackTarget)
            : attackService.DeclareAttackOnPlayer(attacker, Player.InvertPlayer(turnPlayer));

        // As no attack was declared we don't trigger anything.
        if (!result)
        {
            return;
        }

        // Set abilities to 'pending activation' that triggered from playing the card(s).
        triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.AttackDeclaration,
            EventReason = Reason.Rule, // If an effect declared the attack, we may need to add it here instead.
            TargetCharacters = [attacker.CharacterIdentifier],
            TargetPlayer = Player.InvertPlayer(turnPlayer),
            ReasonPlayer = turnPlayer,
        });
    }

    public IEnumerable<RegisteredAbility> GetAbilitiesToActivate()
    {
        return triggeredAbilityStackService.GetTriggeredAbilitiesToActivate().Abilities;
    }

    internal async Task<IEnumerable<IGameStateAction>> GetOpenGameActions(Player player)
    {
        // Get list of cards that can currently be played from hand.
        var cardsToPlay = queryFieldService.GetMatchingCards(
            filter: c => queryCardService.CardIsPlayable(c),
            referencePlayer: player,
            locationSelf: Location.Hand,
            locationOpponent: Location.Unknown,
            exclude: null);
        var playableCards = cardsToPlay.Select(c => new PlayCardAction(c.GlobalId));

        // Get list of cards that can currently be digivolved into based on the existing field.
        var charactersCanDigivolve = queryFieldService.GetMatchingCharacters(
            filter: c => digivolutionService.CharacterIsDigivolveable(c),
            referencePlayer: player,
            locationSelf: Location.BattleArea | Location.BreedingArea,
            locationOpponent: Location.Unknown,
            exclude: null);
        var cardsCanDigivolve = queryFieldService.GetMatchingCards(
            filter: c => digivolutionService.CardIsDigivolveable(c),
            referencePlayer: player,
            locationSelf: Location.Hand,
            locationOpponent: Location.Unknown,
            exclude: null)
            .SelectMany(c => charactersCanDigivolve
                .Where(ch => gameplayService.CanDigivolveAnyCondition(c, ch, null))
                .Select(ch => (Card: c, Character: ch)));
        var digivolveableCards = cardsCanDigivolve.Select(cch => new ProcedureCardAction(
            cch.Card.GlobalId,
            cch.Character.CharacterIdentifier));
        
        // Get list of abilities that can be activated in the main phase.
        var manualAbilities = manualAbilityService.GetActiveManualAbilities(player);
        var manualAbiilityActions = manualAbilities.Select(a => new ActivateAbilityAction(a.AbilityIdentifier));
        
        return [new PassTurnAction(), ..playableCards, ..digivolveableCards, ..manualAbiilityActions];
    }

    public bool DigivolveCard(Player actionPlayer, GameCard card, RegisteredAbility digivolutionCondition, GameCharacter character)
    {
        return gameplayService.DigivolveCard(character, card, digivolutionCondition, actionPlayer, false);
    }

    public void PassTurn(Player turnPlayer)
    {
        gameStateService.SetMemory(turnPlayer, -3);
    }

    public bool PlayCard(Player actionPlayer, GameCard card)
    {
        var result = gameplayService.PlayCards([card], actionPlayer, actionPlayer);
        return result > 0;
    }
}