namespace DCLib.Core.Rules.GameplayServices.Procedure;

using DCLib.Core.Rules.AbilityStateServices.Procedures;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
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