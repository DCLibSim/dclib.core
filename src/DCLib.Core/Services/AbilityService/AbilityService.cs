namespace DCLib.Core.Services.AbilityService;

using Data.Types;
using Game.Models;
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
            var success = ability.Condition(ability, handlerPlayer, properties.Targets, properties.TargetPlayer,
                properties.TriggerEvent, properties.ReasonAbility,
                properties.ReasonAbility is null ? null : GetHandlerPlayer(properties.ReasonAbility));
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

    public Player GetHandlerPlayer(AbilityId abilityId)
    {
        return GetHandlerPlayer(abilityRepository.GetAbilityById(abilityId)!);
    }

    public IEnumerable<AbilityId> GetAbilitiesToActivate()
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
                p => true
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

        var activationLimitInformation = GetAbilityActivationCountInformation(ability);
        if (activationLimitInformation.GlobalGroup is not null && abilityRepository.CheckGlobalActivationCount(activationLimitInformation.GlobalGroup) >= activationLimitInformation.Count)
            || (activationLimitInformation.HandlerGroup is not null && abilityRepository.RegisterHandlerActivationCount(activationLimitInformation.HandlerGroup, activationLimitInformation.ResetEvent)))
        {
            return false;
        }

        // Check the activation condition has been fulfilled.
        if (!ability.Activation(ability, GetHandlerPlayer(ability), properties?.Targets ?? [],
                properties?.TargetPlayer, properties?.TriggerEvent, properties?.ReasonAbility,
                properties?.ReasonAbility is null ? null : GetHandlerPlayer(properties.ReasonAbility)))
        {
            return false;
        }

        // Update the activation details of the ability (count limit and etc.).
        if (activationLimitInformation.GlobalGroup is not null)
        {
            abilityRepository.RegisterGlobalActivationCount(activationLimitInformation.GlobalGroup, activationLimitInformation.ResetEvent);
        }
        else if (activationLimitInformation.HandlerGroup is not null)
        {
            abilityRepository.RegisterHandlerActivationCount(activationLimitInformation.HandlerGroup, activationLimitInformation.ResetEvent);
        }

        // If there is no operation to activate, then we simply return false.
        if (ability.Operation is null)
        {
            return false;
        }

        ability.Operation(ability, GetHandlerPlayer(ability), properties?.Targets ?? [], properties?.TargetPlayer,
            properties?.ReasonAbility,
            properties?.ReasonAbility is null ? null : GetHandlerPlayer(properties.ReasonAbility));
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

    private (HandlerEffectGroup? HandlerGroup, GlobalEffectGroup? GlobalGroup, int Count, TriggerEvent ResetEvent)
        GetAbilityActivationCountInformation(Ability ability)
    {
        if (ability.ActivationLimit is null)
        {
            return (null, null, 0, TriggerEvent.None);
        }
        
        if (!string.IsNullOrWhiteSpace(ability.ActivationLimit.SetId))
        {
            return (null, new(ability.ActivationLimit.SetId, ability.ActivationLimit.Group), (int)ability.ActivationLimit.Count, GetResetEvent(ability.ActivationLimit.ResetType));
        }
        
        return (new HandlerEffectGroup(ability.Handler, ability.ActivationLimit.Group), null, (int)ability.ActivationLimit.Count, GetResetEvent(ability.ActivationLimit.ResetType));

        static TriggerEvent GetResetEvent(AbilityCountResetType resetType)
        {
            return resetType switch
            {
                AbilityCountResetType.Turn => TriggerEvent.TurnEnd,
                AbilityCountResetType.Game => TriggerEvent.None,
                _ => throw new ArgumentOutOfRangeException(nameof(resetType), resetType, null)
            };
        }
    }

    private void IncrementAbilityCount(Ability ability)
    {
        if (ability.ActivationLimit is null)
        {
            return;
        }
    }
}