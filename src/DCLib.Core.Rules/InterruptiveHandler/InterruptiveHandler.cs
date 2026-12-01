namespace DCLib.Core.Rules.InterruptiveHandler;

using AbilityActivationService.Activate;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameMessageService;
using Abstractions.Types;
using BaseQueryServices.Abilities;
using Models;
using Repositories.AbilityRepository;
using Repositories.GameStateRepository;
using Rules.Models;

internal interface IInterruptiveHandler
{
    /// <summary>
    /// Cancel the interrupting event without cancelling other interruptive abilities triggered by it.
    /// </summary>
    /// <param name="eventToCancel">The event we are intending to cancel.</param>
    /// <returns>If the event was successfully cancelled.</returns>
    public bool CancelInterruptingEvent(TriggerEvent eventToCancel);

    /// <summary>
    /// Cancels the targeting of a card during an interruption.
    /// </summary>
    /// <param name="eventToCancel">The event we are intending to cancel.</param>
    /// <param name="gameCardId">The card we're cancelling for.</param>
    /// <returns>If the event for the card was cancelled.</returns>
    public bool CancelInterruptingEventForTarget(TriggerEvent eventToCancel, GameCardId gameCardId);
    
    /// <summary>
    /// Cancels the targeting of a character during an interruption.
    /// </summary>
    /// <param name="eventToCancel">The event we are intending to cancel.</param>
    /// <param name="gameCharacterId">The character we're cancelling for.</param>
    /// <returns>If the event for the character was cancelled.</returns>
    public bool CancelInterruptingEventForTarget(TriggerEvent eventToCancel, GameCharacterId gameCharacterId);

    /// <summary>
    /// Gets the current value of a reduced paid cost for the most recent interruptive current trigger event.
    /// </summary>
    /// <param name="triggerEvent">The event that caused it.</param>
    /// <returns>The total paid cost reduction being applied.</returns>
    public int GetInterruptiveReducePaidCost(TriggerEvent triggerEvent);
    
    /// <summary>
    /// Gets the amount the paid cost of an event could be reduced by, before the event has happened.
    /// Adds up the <c>Value</c> of every pre-check (<see cref="AbilityTypeModifier.PreCheck"/>) immediate ability that would be triggered by the event,
    /// whether it is mandatory or optional, and whichever player it belongs to. No ability's operation is run.
    /// </summary>
    /// <param name="eventProperties">The event that would occur.</param>
    /// <returns>The total possible paid cost reduction.</returns>
    /// <param name="excludeAbility">An ability to leave out of the total.</param>
    public int GetPreCheckReducePaidCost(EventProperties eventProperties, AbilityId? excludeAbility = null);

    /// <summary>
    /// Reduce the paid memory cost of an event.
    /// </summary>
    /// <param name="eventToReduce">The event we are intending to reduce.</param>
    /// <param name="reduceBy">The value to reduce the memory cost by.</param>
    /// <returns>If the memory cost was reduced.</returns>
    public bool ReducePaidCost(TriggerEvent eventToReduce, int reduceBy);
    
    /// <summary>
    /// Triggers all the immediate abilities for a particular event.
    /// </summary>
    /// <param name="eventProperties">The event occurring to trigger immediate abilities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns></returns>
    public Task<InterruptInformation> TriggerInterruptiveAbilities(EventProperties eventProperties, CancellationToken cancellationToken);
}

internal sealed class InterruptiveHandler : IInterruptiveHandler
{
    private const int MaximumInterruptiveWindows = 50;
    
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IGameMessageService gameMessageService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly Stack<InterruptInformation> interruptData = new();

    public InterruptiveHandler(
        IAbilityActivateService abilityActivateService,
        IAbilityRepository abilityRepository,
        IGameStateRepository gameStateRepository,
        IGameMessageService gameMessageService,
        IQueryAbilityService queryAbilityService)
    {
        this.abilityActivateService = abilityActivateService;
        this.abilityRepository = abilityRepository;
        this.gameStateRepository = gameStateRepository;
        this.gameMessageService = gameMessageService;
        this.queryAbilityService = queryAbilityService;
    }
    
    public bool CancelInterruptingEvent(TriggerEvent eventToCancel)
    {
        if (!CurrentEventIs(eventToCancel) || interruptData.First().CancelAction)
        {
            return false;
        }

        var interruptInfo = interruptData.Pop();
        interruptInfo.CancelAction = true;
        interruptData.Push(interruptInfo);
        return true;
    }

    public bool CancelInterruptingEventForTarget(TriggerEvent eventToCancel, GameCardId gameCardId)
    {
        if (!CurrentEventIs(eventToCancel))
        {
            return false;
        }

        var interruptInfo = interruptData.First();
        if (interruptInfo.CancelAction || interruptInfo.CancelledOnCards.Contains(gameCardId))
        {
            return false;
        }
        
        interruptInfo.CancelledOnCards.Add(gameCardId);
        return true;
    }

    public bool CancelInterruptingEventForTarget(TriggerEvent eventToCancel, GameCharacterId gameCharacterId)
    {
        if (!CurrentEventIs(eventToCancel))
        {
            return false;
        }

        var interruptInfo = interruptData.First();
        if (interruptInfo.CancelAction || interruptInfo.CancelledOnCharacters.Contains(gameCharacterId))
        {
            return false;
        }
        
        interruptInfo.CancelledOnCharacters.Add(gameCharacterId);
        return true;
    }

    public int GetInterruptiveReducePaidCost(TriggerEvent triggerEvent)
    {
        if (!CurrentEventIs(triggerEvent))
        {
            return -1;
        }
        
        // CurrentEventIs already handles null values or empty values.
        return interruptData.Last().ReducePaidCost;
    }

    public int GetPreCheckReducePaidCost(EventProperties eventProperties, AbilityId? excludeAbility = null)
    {
        var targetCard = eventProperties.TargetCards.Select(c => (GameCardId?)c).FirstOrDefault();
        var targetCharacter = eventProperties.TargetCharacters.Select(c => (GameCharacterId?)c).FirstOrDefault();
        return GetTriggeredImmediateAbilities(eventProperties)
            .Where(a => a.AbilityTypeModifier.HasFlag(AbilityTypeModifier.PreCheck) && a.Value is not null && a.AbilityIdentifier != excludeAbility)
            .Sum(a => a.Value!(
                a.AbilityIdentifier,
                targetCard,
                targetCharacter,
                eventProperties.TargetPlayer,
                eventProperties.ReasonAbility,
                eventProperties.EventReason));
    }

    public bool ReducePaidCost(TriggerEvent eventToReduce, int reduceBy)
    {
        // TODO: Check whether the applied effect to prevent reducing paid play costs, should be checked here or at the time memory cost is paid.
        if (!CurrentEventIs(eventToReduce))
        {
            return false;
        }
        
        var interruptInfo = interruptData.Pop();
        interruptInfo.ReducePaidCost += reduceBy;
        interruptData.Push(interruptInfo);
        return true;
    }

    public async Task<InterruptInformation> TriggerInterruptiveAbilities(EventProperties eventProperties, CancellationToken cancellationToken)
    {
        if (interruptData.Count >= MaximumInterruptiveWindows)
        {
            // In the special case, where there are 50 immediate abilities interrupting each other, we should limit it to 50 to avoid
            // a memory overflow or leak.
            // As this is not a game state error or exception, we should silently fail here instead of throw an exception.
            return new InterruptInformation(eventProperties.TriggerEvents.FirstOrDefault());
        }
        
        // The interrupt window is tracked by the primary (first) event.
        var triggerEvent = eventProperties.TriggerEvents.FirstOrDefault();
        
        // We need to push the interrupt data to the stack, so that it can be modified while activating this layer's interrupting abilities.
        interruptData.Push(new InterruptInformation(triggerEvent, false, 0));
        
        // Get abilities triggered by the interrupting event.
        var immediateAbilities = GetTriggeredImmediateAbilities(eventProperties);
        if (!immediateAbilities.Any())
        {
            // No interruptive effects to activate, so skip back.
            return interruptData.Pop();
        }

        // Separate turn player's abilities from the opponent in terms of priority.
        var turnPlayer = gameStateRepository.GetTurnPlayer();
        var turnPlayerAbilities = immediateAbilities
            .Where(ability => queryAbilityService.GetHandlerPlayer(ability) == turnPlayer)
            .ToList();
        var opponentAbilities = immediateAbilities.Except(turnPlayerAbilities)
            .ToList();
        
        // Resolve all the turn player's immediate abilities.
        while (turnPlayerAbilities.Count > 0)
        {
            if (turnPlayerAbilities.Count == 1)
            {
                await abilityActivateService.ActivateAbility(turnPlayerAbilities[0], eventProperties, cancellationToken);
                turnPlayerAbilities.RemoveAt(0);
                continue;
            }
            
            var chosenAbilityId = await gameMessageService.ChooseAbility(turnPlayer, turnPlayerAbilities.Select(a => a.AbilityIdentifier), cancellationToken: cancellationToken);
            var chosenAbility = turnPlayerAbilities.First(a => a.AbilityIdentifier == chosenAbilityId);
            await abilityActivateService.ActivateAbility(chosenAbility, eventProperties, cancellationToken);
            turnPlayerAbilities.Remove(chosenAbility);
        }
        
        // Resolve all the opponent's immediate abilities.
        while (opponentAbilities.Count > 0)
        {
            if (opponentAbilities.Count == 1)
            {
                await abilityActivateService.ActivateAbility(opponentAbilities[0], eventProperties, cancellationToken);
                opponentAbilities.Remove(opponentAbilities[0]);
                continue;
            }
            
            var chosenAbilityId = await gameMessageService.ChooseAbility(
                Player.InvertPlayer(turnPlayer),
                opponentAbilities.Select(a => a.AbilityIdentifier),
                cancellationToken: cancellationToken);
            var chosenAbility = opponentAbilities.First(a => a.AbilityIdentifier == chosenAbilityId);
            await abilityActivateService.ActivateAbility(chosenAbility, eventProperties, cancellationToken);
            opponentAbilities.Remove(chosenAbility);
        }
        
        // Return the last interrupt space since it matches.
        var interruptInfo = interruptData.Pop();
        if (!interruptInfo.CancelAction)
        {
            return interruptInfo;
        }

        // Add all targets to the cancelled on if the entire operation was cancelled.
        interruptInfo.CancelledOnCards.AddRange(eventProperties.TargetCards.Except(interruptInfo.CancelledOnCards));
        interruptInfo.CancelledOnCharacters.AddRange(eventProperties.TargetCharacters.Except(interruptInfo.CancelledOnCharacters));
        return interruptInfo;
    }
    
    private IEnumerable<RegisteredAbility> GetTriggeredImmediateAbilities(EventProperties eventProperties)
    {
        return abilityRepository.GetImmediateAbilitiesByEvent(eventProperties.TriggerEvents)
            .Where(a => CanBeTriggered(a, eventProperties))
            // Immediate abilities cannot be activated, while they're currently already activating.
            // So skip these abilities for the trigger, as they won't finish activating until this interrupt stack layer has concluded.
            .Where(a => !abilityActivateService.IsActivating(a.AbilityIdentifier));
    }
    
    private bool CanBeTriggered(RegisteredAbility registeredAbility, EventProperties eventProperties)
    {
        return queryAbilityService.IsHandlerInLocation(registeredAbility)
               && queryAbilityService.IsSatisfyCondition(registeredAbility, eventProperties)
               && IsFieldOrSatisfySingle(registeredAbility, eventProperties);
    }

    private bool CurrentEventIs(TriggerEvent triggerEvent)
    {
        if (interruptData.Count == 0)
        {
            return false;
        }
        
        return interruptData.First().TriggerEvent == triggerEvent;
    }
    
    private bool IsFieldOrSatisfySingle(RegisteredAbility ability, EventProperties properties)
    {
        var handler = queryAbilityService.GetHandler(ability);
        return ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field)
               || handler.Match(
                   crd => properties.TargetCards.Contains(crd),
                   chr =>  properties.TargetCharacters.Contains(chr),
                   _ => false);
    }
}