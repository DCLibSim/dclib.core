namespace DCLib.Core.Rules.GameplayServices.Procedure;

using DCLib.Core.Rules.AbilityStateServices.Procedures;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Memory;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.GameStateRepository;

internal sealed class ProcedureActionService : IProcedureActionService
{
    private IGameStateRepository gameStateRepository;
    private IMemoryService memoryService;
    private IQueryAbilityService queryAbilityService;
    private readonly IProcedureService procedureService;
    private ITriggeredAbilityStackService triggeredAbilityStackService;

    public ProcedureActionService(
        IGameStateRepository gameStateRepository,
        IMemoryService memoryService,
        IQueryAbilityService queryAbilityService,
        IProcedureService procedureService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.gameStateRepository = gameStateRepository;
        this.memoryService = memoryService;
        this.queryAbilityService = queryAbilityService;
        this.procedureService = procedureService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    public async Task<bool> PerformProcedure(
        AbilityId ability,
        GameCardId handler,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        bool payCost,
        OperationFunc operation,
        TriggerEvent trigger,
        Reason reason)
    {
        // The performing ability gives the rest: it is the reason ability, its handler's controller performs it and pays, and the cost is its value.
        var registeredAbility = queryAbilityService.GetRegisteredAbilityById(ability);
        var player = queryAbilityService.GetHandlerPlayer(registeredAbility);
        var cards = targetCards.ToList();
        var characters = targetCharacters.ToList();

        if (payCost)
        {
            var cost = registeredAbility.Value?.Invoke(ability, handler, characters.Count > 0 ? characters[0] : null, null, null, Reason.None) ?? 0;
            if (!gameStateRepository.CanPayCost(player, cost))
            {
                return false;
            }

            memoryService.PayCost(player, cost);
        }

        var result = await operation(ability, player, cards, characters, player, ability, player);
        if (result <= 0)
        {
            return false;
        }

        // The handler card is a target of the event, which reaches the abilities of the character it is now in. A target character may no longer exist.
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = trigger,
            TargetCards = [handler, ..cards.Where(c => !c.Equals(handler))],
            TargetCharacters = characters,
            TargetPlayer = player,
            ReasonAbility = ability,
            EventReason = reason,
            ReasonPlayer = player,
        });
        return true;
    }

    public async Task PerformProcedure(RegisteredAbility ability, GameCharacterId? targetCharacter, bool payCost = true)
    {
        if (!procedureService.IsActive(ability))
        {
            return;
        }
        
        if (ability.Operation is null || ability.Value is null
            || (ability.Target is not null && !ability.Target(ability.AbilityIdentifier, null, targetCharacter, null, null)))
        {
            return;
        }
        
        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        GameCharacterId[] targetCharacters = targetCharacter.HasValue ? [targetCharacter.Value] : [];
        
        // TODO: Perform interruptive effects for the trigger event.
        
        // Pay the memory cost.
        if (payCost)
        {
            var cost = ability.Value(ability.AbilityIdentifier, ability.Handler.AsCard, targetCharacter, null, null, Reason.None);
            if (gameStateRepository.CanPayCost(handlerPlayer, cost))
            {
                memoryService.PayCost(handlerPlayer, cost);
            }
        }
        
        var result = await ability.Operation(ability.AbilityIdentifier, handlerPlayer, [], targetCharacters, handlerPlayer, null, null);
        if (result > 0)
        {
            // If the result is positive, the procedure is considered successful meaning we trigger the event(s).
            var eventReason = (Reason) ability.ReasonModifier;
            
            await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
            {
                TriggerEvent = ability.Event,
                TargetCards = [ability.Handler.AsCard],
                TargetCharacters = targetCharacters,
                TargetPlayer = handlerPlayer,
                EventReason = eventReason,
                ReasonPlayer = handlerPlayer,
            });
        }
    }
}