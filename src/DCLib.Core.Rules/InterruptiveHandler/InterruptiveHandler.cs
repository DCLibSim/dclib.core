namespace DCLib.Core.Rules.InterruptiveHandler;

using AbilityActivationService.Activate;
using Abstractions.Exceptions;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameMessageService;
using Abstractions.Types;
using BaseQueryServices.Abilities;
using Models;
using Repositories.AbilityRepository;
using Repositories.GameStateRepository;
using Rules.Models;

internal sealed class InterruptiveHandler
{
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

    public async Task<InterruptInformation> TriggerInterruptiveAbilities(EventProperties eventProperties, CancellationToken cancellationToken)
    {
        var triggerEvent = eventProperties.TriggerEvent;
        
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
                abilityActivateService.ActivateAbility(turnPlayerAbilities[0], eventProperties);
                turnPlayerAbilities.RemoveAt(0);
                continue;
            }
            
            var chosenAbilityId = await gameMessageService.ChooseAbility(turnPlayer, turnPlayerAbilities.Select(a => a.AbilityIdentifier), cancellationToken: cancellationToken);
            var chosenAbility = turnPlayerAbilities.First(a => a.AbilityIdentifier == chosenAbilityId);
            abilityActivateService.ActivateAbility(chosenAbility, eventProperties);
            turnPlayerAbilities.Remove(chosenAbility);
        }
        
        // Resolve all the opponent's immediate abilities.
        while (opponentAbilities.Count > 0)
        {
            if (opponentAbilities.Count == 1)
            {
                abilityActivateService.ActivateAbility(opponentAbilities[0], eventProperties);
                opponentAbilities.Remove(opponentAbilities[0]);
                continue;
            }
            
            var chosenAbilityId = await gameMessageService.ChooseAbility(
                Player.InvertPlayer(turnPlayer),
                opponentAbilities.Select(a => a.AbilityIdentifier),
                cancellationToken: cancellationToken);
            var chosenAbility = opponentAbilities.First(a => a.AbilityIdentifier == chosenAbilityId);
            abilityActivateService.ActivateAbility(chosenAbility, eventProperties);
            opponentAbilities.Remove(chosenAbility);
        }
        
        // Return the last interrupt space since it matches.
        return interruptData.Pop();
    }
    
    private IEnumerable<RegisteredAbility> GetTriggeredImmediateAbilities(EventProperties eventProperties)
    {
        return abilityRepository.GetImmediateAbilitiesByEvent(eventProperties.TriggerEvent)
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