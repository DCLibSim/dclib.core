namespace DCLib.Core.Rules.GameplayServices.Procedure;

using Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.AbilityStateServices.Procedures;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions.Memory;
using DCLib.Core.Rules.AtomicActions.Move;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedAbilityServices.Activate;
using InterruptiveHandler;

internal sealed class ProcedureActionService : IProcedureActionService
{
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IGameMessageService gameMessageService;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IInterruptiveHandler interruptiveHandler;
    private readonly IMemoryService memoryService;
    private readonly MoveZoneService moveZoneService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IProcedureService procedureService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    public ProcedureActionService(
        IAbilityActivateService abilityActivateService,
        IGameMessageService gameMessageService,
        IGameStateRepository gameStateRepository,
        IInterruptiveHandler interruptiveHandler,
        IMemoryService memoryService,
        MoveZoneService moveZoneService,
        IQueryAbilityService queryAbilityService,
        IProcedureService procedureService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.abilityActivateService = abilityActivateService;
        this.gameMessageService = gameMessageService;
        this.gameStateRepository = gameStateRepository;
        this.interruptiveHandler = interruptiveHandler;
        this.memoryService = memoryService;
        this.moveZoneService = moveZoneService;
        this.queryAbilityService = queryAbilityService;
        this.procedureService = procedureService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    public async Task<bool> PerformProcedure(
        RegisteredAbility ability,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        int? overrideCost = null,
        CancellationToken cancellationToken = default)
    {
        if (!procedureService.IsActive(ability))
        {
            // To perform the procedure, the procedure still needs to be active and satisfy its condition.
            return false;
        }
        
        // As we are at the execution stage, we do not need to check the target and simply assume that either the requirements are being ignored or already satisfied.
        if (ability.Value is null && !overrideCost.HasValue)
        {
            // If the value is null we don't have a cost we can pay unless the cost is overridden.
            return false;
        }
        
        
        // Set up event properties.
        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetExecutingReasonProperties();
        var additionalReasons = reasonAbility?.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Rule) switch
        {
            true => Reason.Rule | reason,
            false => Reason.Effect | reason,
            null => reason
        };
        
        // Get the handler and the player.
        var handlerPlayer = queryAbilityService.GetHandlerPlayer(ability);
        var handler = queryAbilityService.GetHandler(ability);
        
        // Append to the target cards or characters depending on the handler's type.
        targetCards = targetCards.ToArray();
        targetCharacters = targetCharacters.ToArray();
        targetCards = handler.IsCard ? [.. targetCards, handler.AsCard] : targetCards;
        targetCharacters = handler.IsCharacter ? [.. targetCharacters, handler.AsCharacter] : targetCharacters;

        var revealedCards = moveZoneService.RevealCards(targetCards);
        try
        {
            return await PerformProcedureWithRevealedCards(
                ability,
                handlerPlayer,
                handler,
                targetCards,
                targetCharacters,
                reasonAbility,
                reasonPlayer,
                additionalReasons,
                overrideCost,
                cancellationToken);
        }
        finally
        {
            moveZoneService.UnrevealCards(revealedCards);
        }
    }

    private async Task<bool> PerformProcedureWithRevealedCards(
        RegisteredAbility ability,
        Player handlerPlayer,
        AbilityHandler handler,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        RegisteredAbility? reasonAbility,
        Player? reasonPlayer,
        Reason additionalReasons,
        int? overrideCost,
        CancellationToken cancellationToken)
    {
        var eventProperties = new EventProperties
        {
            TriggerEvents = [ability.Event],
            EventReason = (Reason) ability.ReasonModifier | additionalReasons,
            TargetCards = targetCards,
            TargetCharacters = targetCharacters,
            TargetPlayer = handlerPlayer,
            ReasonPlayer = reasonPlayer,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
        };
        
        // Trigger interruptive abilities for the procedure.
        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(eventProperties, cancellationToken);
        if (interruptResult.CancelAction)
        {
            // The entire procedure was cancelled, abort performing the procedure.
            return false;
        }
        
        // Filter out the targets that were cancelled by the interruptive abilities.
        var filteredEventProperties = eventProperties with
        {
            TargetCards = targetCards.Except(interruptResult.CancelledOnCards),
            TargetCharacters = targetCharacters.Except(interruptResult.CancelledOnCharacters),
        };
        if ((handler.IsCard && interruptResult.CancelledOnCards.Contains(handler.AsCard))
            || (handler.IsCharacter && interruptResult.CancelledOnCharacters.Contains(handler.AsCharacter)))
        {
            // If the cancellation was done on the handler of the procedure, we cannot proceed any further.
            return false;
        }

        // The activation condition is checked to make sure the conditions are still satisfied after interruption.
        if (!procedureService.IsSatisfyActivationCondition(ability, filteredEventProperties))
        {
            return false;
        }
        
        // Pay the memory cost.
        var cost = overrideCost ?? ability.Value!(ability.AbilityIdentifier,
            targetCards.Count() == 1 ? targetCards.Single() : null,
            targetCharacters.Count() == 1 ? targetCharacters.Single() : null,
            null,
            null,
            additionalReasons);
        var paidCost = cost - interruptResult.ReducePaidCost;
        if (paidCost > 0 && !gameStateRepository.CanPayCost(handlerPlayer, paidCost))
        {
            // The cost could not be paid, so we do not proceed with the procedure's actions.
            return false;
        }

        if (paidCost > 0)
        {
            memoryService.PayCost(handlerPlayer, paidCost);
        }

        if (ability.Operation is null)
        {
            return false;
        }

        // Procedures happen rather than activate. While the operation runs, the actions it takes are the procedure's own, not those of the effect that forced it.
        // The interrupt window above and the event below still use the outer reason, as the event records what caused the procedure.
        int result;
        abilityActivateService.SetExecutingProcedure(ability.AbilityIdentifier);
        try
        {
            // The operation is told the procedure's own reason, the same one its actions run under, and not the reason of the effect that forced it.
            result = await ability.Operation(
                ability.AbilityIdentifier,
                handlerPlayer,
                targetCards,
                targetCharacters,
                handlerPlayer,
                eventProperties.ReasonAbility,
                eventProperties.EventReason,
                eventProperties.ReasonPlayer);
        }
        finally
        {
            abilityActivateService.SetProcedureAsFinished();
        }

        if (result <= 0)
        {
            return false;
        }

        // If the result is positive, the procedure is considered successful meaning we trigger the event(s).
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEventProperties, cancellationToken);
        return true;
    }

    // public async Task<bool> PerformProcedureStep(
    //     RegisteredAbility ability,
    //     IEnumerable<GameCardId> targetCards,
    //     IEnumerable<GameCharacterId> targetCharacters,
    //     CancellationToken cancellationToken = default)
    // {
    //     var activatingAbility = abilityActivateService.GetExecutingReasonProperties();
    //     abilityStepService.AddStep();
    // }

    public async Task<bool> SelectAndPerformProcedure(Player performingPlayer,
        GameCardId handler,
        TriggerEvent procedureType,
        Reason procedureReasonType,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        bool skipRequirements = false,
        int? overrideCost = null,
        CancellationToken cancellationToken = default)
    {
        var (ability, _, reason) = abilityActivateService.GetExecutingReasonProperties();
        var eventProperties = new EventProperties
        {
            // Procedure lookup uses its exact subtype; event properties retain the enclosing reason for condition and event context.
            TriggerEvents = [procedureType],
            EventReason = procedureReasonType | reason,
            // Define the target(s)
            TargetCards = targetCards,
            TargetCharacters = targetCharacters,
            // Despite the possibility of an opponent activating the ability, the reason player for a procedure remains
            // the owner of the procedure.
            ReasonPlayer = performingPlayer,
            TargetPlayer = performingPlayer,
            ReasonAbility = ability?.AbilityIdentifier,
        };

        var availableProcedures = procedureService.GetProceduresOnExistingTargets(handler,
            procedureReasonType,
            eventProperties,
            skipRequirements,
            overrideCost);

        // Choose the procedure to perform.
        var chosenAbility = availableProcedures.FirstOrDefault();
        if (availableProcedures.Count() > 1)
        {
            // As there is more than one, we need the executing player to choose one of the procedures.
            var chosenAbilityId = await gameMessageService.ChooseAbility(
                performingPlayer,
                availableProcedures.Select(a => a.AbilityIdentifier),
                false,
                cancellationToken);
            chosenAbility = availableProcedures.SingleOrDefault(a => a.AbilityIdentifier == chosenAbilityId);
        }

        if (chosenAbility is null)
        {
            // No ability was available to be chosen, so we stop performing it.
            return false;
        }

        return await PerformProcedure(chosenAbility, targetCards, targetCharacters, overrideCost, cancellationToken);
    }
}