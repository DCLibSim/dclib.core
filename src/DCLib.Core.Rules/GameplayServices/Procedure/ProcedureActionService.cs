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

/// <summary>
/// A service for performing the procedure ability.
/// </summary>
internal interface IProcedureActionService
{
    /// <summary>
    /// Performs a procedure ability against an optional target, paying its cost and triggering any
    /// abilities that respond to the procedure.
    /// </summary>
    /// <param name="ability">The procedure ability to perform.</param>
    /// <param name="targetCharacter">The character to perform the procedure on, or <c>null</c> if it has no target.</param>
    /// <param name="payCost">
    /// Whether the memory cost should be paid. Pass <c>false</c> when the cost has already been paid or is being skipped.
    /// Defaults to <c>true</c>.
    /// </param>
    /// <remarks>
    /// Does nothing if the ability has no operation or cost definition, or if <paramref name="targetCharacter"/> does not
    /// satisfy the ability's target requirement. Triggered abilities are only queued if the operation
    /// returns a positive result.
    /// </remarks>
    public void PerformProcedure(RegisteredAbility ability, GameCharacterId? targetCharacter, bool payCost = true);
}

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

    public void PerformProcedure(RegisteredAbility ability, GameCharacterId? targetCharacter, bool payCost = true)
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
            var cost = ability.Value(ability.AbilityIdentifier, null, null, null, null);
            if (gameStateRepository.CanPayCost(handlerPlayer, cost))
            {
                memoryService.PayCost(handlerPlayer, cost);
            }
        }
        
        var result = ability.Operation(ability.AbilityIdentifier, handlerPlayer, [], targetCharacters, handlerPlayer, null, null);
        if (result > 0)
        {
            // If the result is positive, the procedure is considered successful meaning we trigger the event(s).
            var eventReason = (Reason) ability.ReasonModifier;
            
            triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(new EventProperties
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