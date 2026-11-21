namespace DCLib.Core.Rules.GameplayServices.PlayerAction;

using System.Threading.Tasks;
using AbilityActivationService.Activate;
using Abstractions.Exceptions;
using DCLib.Core.Rules.AbilityStateServices.ManualAbility;
using DCLib.Core.Rules.AbilityStateServices.Procedures;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Memory;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.BaseQueryServices.Field;
using DCLib.Core.Rules.DerivedQueryServices.Cards;
using DCLib.Core.Rules.GameplayServices.Attack;
using DCLib.Core.Rules.GameplayServices.Play;
using DCLib.Core.Rules.GameplayServices.Procedure;
using DCLib.Core.Rules.Models;

/// <summary>
/// Defines the actions a player can do explicitly.
/// </summary>
internal sealed class PlayerActionService
{
    private readonly AttackService attackService;
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IManualAbilityService manualAbilityService;
    private readonly IMemoryService memoryService;
    private readonly PlayCardService playCardService;
    private readonly IProcedureActionService procedureActionService;
    private readonly IProcedureService procedureService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryFieldService queryFieldService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public PlayerActionService(
        AttackService attackService,
        IAbilityActivateService abilityActivateService,
        IManualAbilityService manualAbilityService,
        IMemoryService memoryService,
        PlayCardService playCardService,
        IProcedureActionService procedureActionService,
        IProcedureService procedureService,
        IQueryAbilityService queryAbilityService,
        IQueryCardService queryCardService,
        IQueryFieldService queryFieldService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.attackService = attackService;
        this.abilityActivateService = abilityActivateService;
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

    public Task<bool> ActivateManualAbility(AbilityId abilityId, CancellationToken cancellationToken = default)
    {
        var ability = queryAbilityService.GetRegisteredAbilityById(abilityId);
        return abilityActivateService.ActivateAbility(ability, null, cancellationToken);
    }

    public async Task<bool> ActivateTriggeredAbility(AbilityId abilityId)
    {
        // If an ability was successfully removed from the triggered ability stack, activate the ability.
        var ability = queryAbilityService.GetAbilityById(abilityId);
        var result = triggeredAbilityStackService.RemoveTriggeredAbilityFromStack(ability);
        if (result && ability is RegisteredAbility registeredAbility)
        {
            // TODO: Check if Location checking of an ability should be moved here.
            await abilityActivateService.ActivateAbility(registeredAbility);
        }
        
        return result;
    }

    public async Task DeclareAttack(Player turnPlayer, GameCharacter attacker, GameCharacter? attackTarget, CancellationToken cancellationToken)
    {
        var result = attackTarget is not null
            ? await attackService.DeclareAttackOnCharacter(attacker, attackTarget, cancellationToken)
            : await attackService.DeclareAttackOnPlayer(attacker, Player.InvertPlayer(turnPlayer), cancellationToken);

        // As no attack was declared we don't trigger anything.
        if (!result)
        {
            return;
        }

        // Set abilities to 'pending activation' that triggered from playing the card(s).
        // TODO: Check if this should be moved to the Attack Service.
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.AttackDeclaration,
            EventReason = Reason.Rule, // If an effect declared the attack, we may need to add it here instead.
            TargetCharacters = [attacker.CharacterIdentifier],
            TargetPlayer = Player.InvertPlayer(turnPlayer),
            ReasonPlayer = turnPlayer,
        }, cancellationToken);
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
        var playableCards = cardsToPlay.Select(c => new PlayCardAction(c.GlobalId))
            .ToList();

        // Get list of abilities that can perform themselves and their target(s).
        var procedures = procedureService.GetAvailableProcedures(player);
        
        // Get list of abilities that can be activated in the main phase. ;
        var manualAbiilityActions = manualAbilityService.GetActiveManualAbilities(player)
            .Select(a => new ManualAbilityAction(a.AbilityIdentifier))
            .ToList();
        
        // Get attack operations.
        var attackOperations = attackService.GetAttackOptions(player)
            .Select(a => new AttackAction(a.Attacker, a.Target))
            .ToList();
        
        return [new PassTurnAction(), ..playableCards, ..procedures, ..manualAbiilityActions, ..attackOperations];
    }

    public void PassTurn(Player turnPlayer)
    {
        memoryService.SetMemory(turnPlayer, -3);
    }
    
    public Task PerformProcedure(ProcedureCardAction procedureAction, CancellationToken cancellationToken)
    {
        var ability = queryAbilityService.GetAbilityById(procedureAction.ProcedureAbilityId);
        if (ability is not RegisteredAbility registeredAbility)
        {
            throw new InvalidGameOperationException($"The ability {procedureAction.ProcedureAbilityId} is not a registered procedure ability.");
        }

        return procedureActionService.PerformProcedure(
            registeredAbility,
            [],
            procedureAction.GameCharacterId.HasValue ? [procedureAction.GameCharacterId.Value] : [],
            null,
            cancellationToken);
    }

    public async Task<bool> PlayCard(Player actionPlayer, GameCard card)
    {
        var result = await playCardService.PlayCards([card], actionPlayer, actionPlayer);
        return result > 0;
    }
}