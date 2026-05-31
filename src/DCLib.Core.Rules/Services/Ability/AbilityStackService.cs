namespace DCLib.Core.Rules.Services.Ability;

using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Repositories.AbilityRepository;
using Repositories.AbilityStackRepository;
using Repositories.AbilityStackRepository.Models;
using Repositories.GameStateRepository;

internal sealed class AbilityStackService : IAbilityStackService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityStackRepository abilityStackRepository;
    private readonly IAbilityContextService abilityContextService;
    private readonly IGameStateRepository gameStateRepository;

    public AbilityStackService(
        IAbilityRepository abilityRepository,
        IAbilityStackRepository abilityStackRepository,
        IAbilityContextService abilityContextService,
        IGameStateRepository gameStateRepository)
    {
        this.abilityRepository = abilityRepository;
        this.abilityStackRepository = abilityStackRepository;
        this.abilityContextService = abilityContextService;
        this.gameStateRepository = gameStateRepository;
    }
    
    public bool RemoveTriggeredAbilityFromStack(AbilityId abilityId)
    {
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");
        if (ability.AbilityType is not AbilityType.Triggered)
        {
            return false;
        }

        // Attempt to remove the ability from the stack if it exists on the most recent stack.
        if (!abilityStackRepository.RemoveTriggeredAbility(abilityId))
        {
            return false;
        }

        // Regardless of whether the activation was successful, the ability was successfully popped
        // from the stack.
        return true;
    }

    public IReadOnlyList<AbilityId> AddTriggeredAbilitiesToCluster(EventProperties properties)
    {
        var abilities = abilityRepository.GetTriggeredAbilitiesByEvent(properties.TriggerEvent);
        var abilitiesTriggered = new List<AbilityId>();
        var triggerCluster = new TriggerCluster();
        foreach (var ability in abilities)
        {
            // Check ability's handler is in the correct location and its trigger condition is satisfied.
            if (!abilityContextService.IsHandlerInLocation(ability) || !abilityContextService.IsSatisfyCondition(ability, properties))
            {
                continue;
            }

            abilitiesTriggered.Add(ability.AbilityIdentifier);
            var turnPlayer = gameStateRepository.GetTurnPlayer();
            if (turnPlayer == abilityContextService.GetHandlerPlayer(ability))
            {
                triggerCluster.TurnPlayerAbilities.Add(new TriggeredAbility(ability, properties));
            }
            else
            {
                triggerCluster.OpponentAbilities.Add(new TriggeredAbility(ability, properties));
            }
        }

        abilityStackRepository.AddToNextTriggerCluster(triggerCluster);
        return abilitiesTriggered;
    }

    public bool AddTriggerClusterToAbilityStack()
    {
        return abilityStackRepository.AddTriggerClusterToAbilityStack();
    }

    public (Player Player, IEnumerable<AbilityId> Abilities) GetTriggeredAbilitiesToActivate()
    {
        var (isTurnPlayer, abilities) = abilityStackRepository.GetTriggeredAbilitiesToActivate();
        var turnPlayer = gameStateRepository.GetTurnPlayer();
        return (
            Player: isTurnPlayer ? turnPlayer : Player.InvertPlayer(turnPlayer),
            Abilities: abilities);
    }
}