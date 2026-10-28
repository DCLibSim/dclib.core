namespace DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.AbilityStackRepository;
using DCLib.Core.Rules.Repositories.AbilityStackRepository.Models;
using DCLib.Core.Rules.Repositories.GameStateRepository;

internal sealed class TriggeredAbilityStackService : ITriggeredAbilityStackService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityStackRepository abilityStackRepository;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IGameStateRepository gameStateRepository;

    public TriggeredAbilityStackService(
        IAbilityRepository abilityRepository,
        IAbilityStackRepository abilityStackRepository,
        IQueryAbilityService queryAbilityService,
        IGameStateRepository gameStateRepository)
    {
        this.abilityRepository = abilityRepository;
        this.abilityStackRepository = abilityStackRepository;
        this.queryAbilityService = queryAbilityService;
        this.gameStateRepository = gameStateRepository;
    }

    public IReadOnlyList<RegisteredAbility> AddTriggeredAbilitiesToCluster(EventProperties properties)
    {
        // Fire off all event hooks, as event hooks are mandatory and are not allowed to mutate game state
        // we can fire all of them off in any order.
        var eventHooks = abilityRepository.GetEventHooksByEvent(properties.TriggerEvent)
            .Where(ability => queryAbilityService.IsHandlerInLocation(ability)
                              && queryAbilityService.IsSatisfyCondition(ability, properties)
                              && IsFieldOrSatisfySingle(ability, properties));

        foreach (var ability in eventHooks)
        {
            if (ability.Operation is null)
            {
                continue;

            }

            ability.Operation(
                ability: ability.AbilityIdentifier,
                user: queryAbilityService.GetHandlerPlayer(ability),
                targetCards: properties.TargetCards,
                targetCharacters: properties.TargetCharacters,
                targetPlayer: properties.TargetPlayer,
                reasonAbility: properties.ReasonAbility,
                reasonPlayer: properties.ReasonPlayer);
        }

        // Trigger main triggered abilities.
        var abilities = abilityRepository.GetTriggeredAbilitiesByEvent(properties.TriggerEvent);
        var abilitiesTriggered = new List<RegisteredAbility>();
        var triggerCluster = new TriggerCluster();
        foreach (var ability in abilities)
        {
            // Check ability's handler is in the correct location and its trigger condition is satisfied.
            if (!queryAbilityService.IsHandlerInLocation(ability)
                || !queryAbilityService.IsSatisfyCondition(ability, properties)
                || !IsFieldOrSatisfySingle(ability, properties))
            {
                continue;
            }

            abilitiesTriggered.Add(ability);
            var turnPlayer = gameStateRepository.GetTurnPlayer();
            if (turnPlayer == queryAbilityService.GetHandlerPlayer(ability))
            {
                triggerCluster.TurnPlayerAbilities.Add(new TriggeredAbility(ability, properties));
            }
            else
            {
                triggerCluster.OpponentAbilities.Add(new TriggeredAbility(ability, properties));
            }
        }

        // Merge the two trigger clusters
        abilityStackRepository.AddToNextTriggerCluster(triggerCluster);
        return abilitiesTriggered;
    }

    public bool AddTriggerClusterToAbilityStack()
    {
        return abilityStackRepository.AddTriggerClusterToAbilityStack();
    }

    public (Player Player, IEnumerable<RegisteredAbility> Abilities) GetTriggeredAbilitiesToActivate()
    {
        var (isTurnPlayer, abilities) = abilityStackRepository.GetTriggeredAbilitiesToActivate();
        var turnPlayer = gameStateRepository.GetTurnPlayer();
        return (
            Player: isTurnPlayer ? turnPlayer : Player.InvertPlayer(turnPlayer),
            Abilities: abilities);
    }
    
    public bool RemoveTriggeredAbilityFromStack(Ability ability)
    {
        if (ability.AbilityType is not AbilityType.Triggered)
        {
            return false;
        }

        // Attempt to remove the ability from the stack if it exists on the most recent stack.
        if (!abilityStackRepository.RemoveTriggeredAbility(ability.AbilityIdentifier))
        {
            return false;
        }
        
        // TODO: As ActivateAbilityService may not be able to check the Handler Location, and it may only affect triggered ability activation. Do a location check here.

        // Regardless of whether the activation was successful, the ability was successfully popped
        // from the stack.
        return true;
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