namespace DCLib.Core.Rules.Services;

using System.Threading.Tasks;
using Ability;
using AbilityStateServices.ManualAbility;
using AbilityStateServices.Procedures;
using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Types;
using BaseQueryServices.Field;
using DerivedQueryServices.Cards;
using Models;

/// <summary>
/// Defines the actions a player can do explicitly.
/// </summary>
internal sealed class PlayerActionService
{
    private readonly IAbilityService abilityService;
    private readonly AttackService attackService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;
    private readonly IQueryCardService queryCardService;
    private readonly IGameStateService gameStateService;
    private readonly IManualAbilityService manualAbilityService;
    private readonly IProcedureService procedureService;
    private readonly GameplayService gameplayService;
    private readonly IQueryFieldService queryFieldService;
    
    public PlayerActionService(
        IAbilityService abilityService,
        AttackService attackService,
        ITriggeredAbilityStackService triggeredAbilityStackService,
        IQueryCardService queryCardService,
        IGameStateService gameStateService,
        IManualAbilityService manualAbilityService,
        IProcedureService procedureService,
        GameplayService gameplayService,
        IQueryFieldService queryFieldService)
    {
        this.abilityService = abilityService;
        this.attackService = attackService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
        this.queryCardService = queryCardService;
        this.gameStateService = gameStateService;
        this.manualAbilityService = manualAbilityService;
        this.procedureService = procedureService;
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
            filter: queryCardService.CardIsPlayable,
            referencePlayer: player,
            locationSelf: Location.Hand,
            locationOpponent: Location.Unknown,
            exclude: null);
        var playableCards = cardsToPlay.Select(c => new PlayCardAction(c.GlobalId));

        // Get list of abilities that can perform theimselves and their target(s).
        var procedures = procedureService.GetAvailableProcedures(player);
        
        // Get list of abilities that can be activated in the main phase.
        var manualAbilities = manualAbilityService.GetActiveManualAbilities(player);
        var manualAbiilityActions = manualAbilities.Select(a => new ActivateAbilityAction(a.AbilityIdentifier));
        
        return [new PassTurnAction(), ..playableCards, ..procedures, ..manualAbiilityActions];
    }

    public void PassTurn(Player turnPlayer)
    {
        gameStateService.SetMemory(turnPlayer, -3);
    }
    
    public void PerformProcedure(ProcedureCardAction procedureAction)
    {
        var ability = abilityService.GetAbilityById(procedureAction.ProcedureAbilityId);
        if (ability is not RegisteredAbility registeredAbility)
        {
            throw new InvalidOperationException($"The ability {procedureAction.ProcedureAbilityId} is not a registered procedure ability.");
        }

        procedureService.PerformProcedure(registeredAbility, procedureAction.GameCharacterId, payCost: true);
    }

    public bool PlayCard(Player actionPlayer, GameCard card)
    {
        var result = gameplayService.PlayCards([card], actionPlayer, actionPlayer);
        return result > 0;
    }
}