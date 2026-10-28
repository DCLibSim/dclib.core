namespace DCLib.Core.Rules.Services;

using System.Threading.Tasks;
using AbilityActivationService;
using AbilityStateServices.ManualAbility;
using AbilityStateServices.Procedures;
using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Types;
using AtomicActions.Memory;
using BaseQueryServices.Abilities;
using BaseQueryServices.Field;
using DerivedQueryServices.Cards;
using Models;

/// <summary>
/// Defines the actions a player can do explicitly.
/// </summary>
internal sealed class PlayerActionService
{
    private readonly AttackService attackService;
    private readonly IActivateAbilityService activateAbilityService;
    private readonly IGameStateService gameStateService;
    private readonly IManualAbilityService manualAbilityService;
    private readonly MemoryService memoryService;
    private readonly PlayCardService playCardService;
    private readonly IProcedureActionService procedureActionService;
    private readonly IProcedureService procedureService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryFieldService queryFieldService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public PlayerActionService(AttackService attackService, IActivateAbilityService activateAbilityService, IGameStateService gameStateService, IManualAbilityService manualAbilityService, MemoryService memoryService, PlayCardService playCardService, IProcedureActionService procedureActionService, IProcedureService procedureService, IQueryAbilityService queryAbilityService, IQueryCardService queryCardService, IQueryFieldService queryFieldService, ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.attackService = attackService;
        this.activateAbilityService = activateAbilityService;
        this.gameStateService = gameStateService;
        this.manualAbilityService = manualAbilityService;
        this.memoryService = memoryService;
        this.playCardService = playCardService;
        this.procedureActionService = procedureActionService;
        this.procedureService = procedureService;
        this.queryAbilityService = queryAbilityService;
        this.queryCardService = queryCardService;
        this.queryFieldService = queryFieldService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    public bool ActivateManualAbility(AbilityId abilityId)
    {
        var ability = queryAbilityService.GetRegisteredAbilityById(abilityId);
        var result = activateAbilityService.ActivateAbility(ability);
        return result;
    }

    public bool ActivateTriggeredAbility(AbilityId abilityId)
    {
        // If an ability was successfully removed from the triggered ability stack, activate the ability.
        var ability = queryAbilityService.GetAbilityById(abilityId);
        var result = triggeredAbilityStackService.RemoveTriggeredAbilityFromStack(ability);
        if (result && ability is RegisteredAbility registeredAbility)
        {
            activateAbilityService.ActivateAbility(registeredAbility);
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

        // Get list of abilities that can perform themselves and their target(s).
        var procedures = procedureService.GetAvailableProcedures(player);
        
        // Get list of abilities that can be activated in the main phase.
        var manualAbilities = manualAbilityService.GetActiveManualAbilities(player);
        var manualAbiilityActions = manualAbilities.Select(a => new ActivateAbilityAction(a.AbilityIdentifier));
        
        return [new PassTurnAction(), ..playableCards, ..procedures, ..manualAbiilityActions];
    }

    public void PassTurn(Player turnPlayer)
    {
        memoryService.SetMemory(turnPlayer, -3);
    }
    
    public void PerformProcedure(ProcedureCardAction procedureAction)
    {
        var ability = queryAbilityService.GetAbilityById(procedureAction.ProcedureAbilityId);
        if (ability is not RegisteredAbility registeredAbility)
        {
            throw new InvalidOperationException($"The ability {procedureAction.ProcedureAbilityId} is not a registered procedure ability.");
        }

        procedureActionService.PerformProcedure(registeredAbility, procedureAction.GameCharacterId, payCost: true);
    }

    public bool PlayCard(Player actionPlayer, GameCard card)
    {
        var result = playCardService.PlayCards([card], actionPlayer, actionPlayer);
        return result > 0;
    }
}