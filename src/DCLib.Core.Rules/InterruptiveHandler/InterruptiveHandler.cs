namespace DCLib.Core.Rules.InterruptiveHandler;

using AbilityActivationService.Activate;
using AbilityStateServices.Immediate;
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
    /// <remarks>
    /// The total includes the reduction that an earlier interrupt window of the same action gave, so that an ability in a later window (such as DigiXros
    /// after Yuu Amano) can tell how far the cost has already come down.
    /// </remarks>
    public int GetInterruptiveReducePaidCost(TriggerEvent triggerEvent);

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
    /// <param name="carriedReducePaidCost">The paid cost reduction that an earlier interrupt window of the same action already gave.</param>
    /// <returns></returns>
    /// <remarks>
    /// The carried reduction only changes what <see cref="GetInterruptiveReducePaidCost"/> reports. It is not added to the returned information's
    /// reduced paid cost, because the caller adds up every window's own reduction when it pays and would otherwise pay for the earlier window twice.
    /// </remarks>
    public Task<InterruptInformation> TriggerInterruptiveAbilities(EventProperties eventProperties, CancellationToken cancellationToken, int carriedReducePaidCost = 0);
}

internal sealed class InterruptiveHandler : IInterruptiveHandler
{
    private const int MaximumInterruptiveWindows = 50;
    
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IGameMessageService gameMessageService;
    private readonly IImmediateAbilityService immediateAbilityService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly Stack<InterruptInformation> interruptData = new();

    public InterruptiveHandler(
        IAbilityActivateService abilityActivateService,
        IAbilityRepository abilityRepository,
        IGameStateRepository gameStateRepository,
        IGameMessageService gameMessageService,
        IImmediateAbilityService immediateAbilityService,
        IQueryAbilityService queryAbilityService)
    {
        this.abilityActivateService = abilityActivateService;
        this.abilityRepository = abilityRepository;
        this.gameStateRepository = gameStateRepository;
        this.gameMessageService = gameMessageService;
        this.immediateAbilityService = immediateAbilityService;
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
        // Read the first item of the stack because a stack enumerates from its top, and the top is the window that is currently open, whereas the last
        // item is the outermost window, which is a different window whenever interrupts are nested.
        var current = interruptData.First();

        // Add the carried reduction to the window's own because the earlier window it came from has already been discarded from the stack.
        return current.CarriedReducePaidCost + current.ReducePaidCost;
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

    public async Task<InterruptInformation> TriggerInterruptiveAbilities(EventProperties eventProperties, CancellationToken cancellationToken, int carriedReducePaidCost = 0)
    {
        var triggerEvent = eventProperties.TriggerEvents.First();
        if (interruptData.Count >= MaximumInterruptiveWindows)
        {
            // In the special case, where there are 50 immediate abilities interrupting each other, we should limit it to 50 to avoid
            // a memory overflow or leak.
            // As this is not a game state error or exception, we should silently fail here instead of throw an exception.
            return new InterruptInformation(triggerEvent);
        }
        
        // We need to push the interrupt data to the stack, so that it can be modified while activating this layer's interrupting abilities.
        interruptData.Push(new InterruptInformation(triggerEvent, false, 0) { CarriedReducePaidCost = carriedReducePaidCost });
        
        // Get abilities triggered by the interrupting event.
        var immediateAbilities = immediateAbilityService.GetTriggeredImmediateAbilities(eventProperties);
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