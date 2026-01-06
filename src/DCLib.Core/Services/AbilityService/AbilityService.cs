namespace DCLib.Core.Services.AbilityService;

using Data.Types;
using Game.Models;
using Game.Types;
using Models;
using Repositories.AbilityRepository;
using Repositories.AbilityRepository.Models;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

internal sealed class AbilityService
{
    private readonly IAbilityRepository abilityRepository;
    
    private readonly IGameFieldRepository gameFieldRepository;
    
    private readonly IGameStateRepository gameStateRepository;

    private readonly LinkedList<TriggerCluster> triggeredAbilityStack = new();

    private readonly LinkedList<AbilityId> activatingEffects = new();

    private TriggerCluster? nextTriggerCluster;

    public AbilityService(IAbilityRepository abilityRepository, IGameFieldRepository gameFieldRepository, IGameStateRepository gameStateRepository)
    {
        this.abilityRepository = abilityRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
    }

    public bool ActivateAbility(AbilityId abilityId)
    {
        var ability = abilityRepository.GetAbilityById(abilityId)
                      ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");
        return ActivateAbility(ability);
    }

    public IReadOnlyList<AbilityId> AddTriggeredAbilitiesToCluster(EventProperties properties)
    {
        var abilities = abilityRepository.GetTriggeredAbilitiesByEvent(properties.TriggerEvent);
        var abilitiesTriggered = new List<AbilityId>();
        foreach (var ability in abilities)
        {
            // Check if the ability fulfils its conditions.
            var handlerPlayer = GetHandlerPlayer(ability);
            var success = ability.Condition(
                ability: ability.AbilityIdentifier,
                user: handlerPlayer,
                targetCards: properties.TargetCards,
                targetInstaces: properties.TargetInstances,
                targetPlayer: properties.TargetPlayer,
                triggerEvent: properties.TriggerEvent,
                reasonAbility: properties.ReasonAbility.HasValue ? properties.ReasonAbility : null,
                reasonPlayer: GetReasonPlayer(properties));
            if (!success)
            {
                continue;
            }

            abilitiesTriggered.Add(ability.AbilityIdentifier);
            nextTriggerCluster ??= new TriggerCluster();
            var turnPlayer = gameStateRepository.GetTurnPlayer();
            if (turnPlayer == handlerPlayer)
            {
                nextTriggerCluster.TurnPlayerAbilities.Add(new(ability, properties));
            }
            else
            {
                nextTriggerCluster.OpponentAbilities.Add(new(ability, properties));
            }
        }

        return abilitiesTriggered;
    }

    public bool AddTriggerClusterToAbilityStack()
    {
        if (nextTriggerCluster is null)
        {
            return false;
        }
        
        triggeredAbilityStack.AddLast(nextTriggerCluster);
        return true;
    }

    public AbilityId? GetCurrentActivatingAbility()
    {
        return activatingEffects.LastOrDefault();
    }

    public Player GetHandlerPlayer(AbilityId abilityId)
    {
        return GetHandlerPlayer(abilityRepository.GetAbilityById(abilityId)!);
    }

    public IEnumerable<AbilityId> GetTriggeredAbilitiesToActivate()
    {
        if (triggeredAbilityStack.Count == 0 || triggeredAbilityStack.Last is null)
        {
            return [];
        }
        
        var currentTriggerCluster = triggeredAbilityStack.Last.Value;
        return currentTriggerCluster.IsTurnPlayerChoice
            ? currentTriggerCluster.TurnPlayerAbilities.Select(a => a.Ability.AbilityIdentifier)
            : currentTriggerCluster.OpponentAbilities.Select(a => a.Ability.AbilityIdentifier);
    }

    private bool AbilityHandlerIsInCorrectLocation(Ability ability)
    {
        return ability.Handler
            .Match(
                c => (gameFieldRepository.GetCardLocation(c) & ability.Location) > 0,
                i => (gameFieldRepository.GetInstanceLocation(i) & ability.Location) > 0,
                _ => true
            );
    }

    private bool ActivateAbility(Ability ability, EventProperties? properties = null)
    {
        // Only activated, triggered, or immediate abilities can be activated.
        if (ability.AbilityType is not (AbilityType.Activated or AbilityType.Triggered or AbilityType.Immediate))
        {
            throw new ArgumentOutOfRangeException($"Ability type {ability.AbilityType} not supported.");
        }
        
        // Check the ability's handler is in its correct location.
        if (!AbilityHandlerIsInCorrectLocation(ability))
        {
            return false;
        }

        var (handlerGroup, globalGroup, count, resetEvent) = GetAbilityActivationCountInformation(ability);
        if ((globalGroup is not null &&
             abilityRepository.CheckGlobalActivationCount(globalGroup) >= count) ||
            (handlerGroup is not null &&
             abilityRepository.CheckHandlerActivationCount(handlerGroup) >= count))
        {
            return false;
        }

        // Check the activation condition has been fulfilled.
        if (!ability.Activation(
            ability.AbilityIdentifier,
            GetHandlerPlayer(ability),
            properties?.TargetCards ?? [],
            properties?.TargetInstances ?? [],
            properties?.TargetPlayer,
            properties?.TriggerEvent,
            properties?.ReasonAbility,
            properties is not null ? GetReasonPlayer(properties) : null))
        {
            return false;
        }

        // Update the activation details of the ability (e.g. count limit, and etc.).
        activatingEffects.AddLast(ability.AbilityIdentifier);
        if (globalGroup is not null)
        {
            abilityRepository.RegisterGlobalActivationCount(globalGroup, new(resetEvent, 0));
        }
        else if (handlerGroup is not null)
        {
            abilityRepository.RegisterHandlerActivationCount(handlerGroup, new (resetEvent, 0));
        }

        // If there is no operation to activate, then we simply return false.
        if (ability.Operation is null)
        {
            return false;
        }

        ability.Operation(
            ability.AbilityIdentifier,
            GetHandlerPlayer(ability),
            properties?.TargetCards ?? [],
            properties?.TargetInstances ?? [],
            properties?.TargetPlayer,
            properties?.ReasonAbility,
            properties is not null ? GetReasonPlayer(properties) : null);

        activatingEffects.Remove(ability.AbilityIdentifier);
        return true;
    }

    private Player GetHandlerPlayer(Ability ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        
        // Get the player that will handle the ability depending on what it's assigned to.
        return ability.Handler
            .Match(
                c => gameFieldRepository.GetCardController(c)!.Value,
                i => gameFieldRepository.GetInstanceController(i)!.Value,
                p => p);
    }

    private static (HandlerEffectGroup? HandlerGroup, GlobalEffectGroup? GlobalGroup, int Count, ResetEvent ResetEvent) GetAbilityActivationCountInformation(Ability ability)
    {
        if (ability.ActivationLimit is null)
        {
            return ability.AbilityType switch
            {
                AbilityType.Immediate => throw new InvalidOperationException("All immediate abilities should have a corresponding activation limit."),
                _ => (HandlerGroup: null, GlobalGroup: null, Count: 0, ResetEvent: ResetEvent.None)
            };
        }
        
        if (!string.IsNullOrWhiteSpace(value: ability.ActivationLimit.SetId))
        {
            return (
                HandlerGroup: null,
                GlobalGroup: new (SetId: ability.ActivationLimit.SetId, Group: ability.ActivationLimit.Group),
                Count: (int)ability.ActivationLimit.Count,
                ResetEvent: GetResetEvent(resetType: ability.ActivationLimit.ResetType));
        }
        
        return (
            HandlerGroup: new HandlerEffectGroup(ability.Handler, ability.ActivationLimit.Group),
            GlobalGroup: null,
            Count: (int) ability.ActivationLimit.Count,
            ResetEvent: GetResetEvent(resetType: ability.ActivationLimit.ResetType));

        static ResetEvent GetResetEvent(AbilityCountResetType resetType)
        {
            return resetType switch
            {
                AbilityCountResetType.Turn => ResetEvent.TurnEnd,
                AbilityCountResetType.Game => ResetEvent.LeaveZone,
                AbilityCountResetType.ImmediateTriggerResolved => ResetEvent.ImmediateTriggerEnd,
                AbilityCountResetType.TriggerResolved => ResetEvent.StackResolved,
                _ => throw new ArgumentOutOfRangeException(paramName: nameof(resetType), actualValue: resetType, message: null)
            };
        }
    }

    private Player? GetReasonPlayer(EventProperties eventProperties)
    {
        return eventProperties.ReasonAbility.HasValue ? GetHandlerPlayer(eventProperties.ReasonAbility.Value) : eventProperties.ReasonPlayer;
    }
}