namespace DCLib.Core.Rules.StateServices;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.AbilityStackRepository;
using DCLib.Core.Rules.Repositories.AbilityStackRepository.Models;
using DCLib.Core.Rules.Repositories.GameStateRepository;

/// <summary>
/// Manages the stack of triggered abilities, handling activation order and clustering for game events.
/// </summary>
internal interface ITriggeredAbilityStackService
{
    /// <summary>
    /// Adds the current trigger cluster to the ability stack for processing.
    /// </summary>
    /// <returns>True if the cluster was added successfully.</returns>
    public bool AddTriggerClusterToAbilityStack();

    /// <summary>
    /// Adds triggered abilities that match the event properties to a new cluster.
    /// </summary>
    /// <param name="properties">The properties of the triggering event.</param>
    /// <returns>A read-only list of ability IDs added to the cluster.</returns>
    public IReadOnlyList<AbilityId> AddTriggeredAbilitiesToCluster(EventProperties properties);

    /// <summary>
    /// Retrieves the player and their triggered abilities ready for activation.
    /// </summary>
    /// <returns>A tuple containing the player and their activatable abilities.</returns>
    public (Player Player, IEnumerable<AbilityId> Abilities) GetTriggeredAbilitiesToActivate();
    
    /// <summary>
    /// Activates a specific triggered ability from the stack.
    /// </summary>
    /// <param name="abilityId">The ID of the triggered ability to activate.</param>
    /// <returns>True if activation succeeded, false otherwise.</returns>
    public bool RemoveTriggeredAbilityFromStack(AbilityId abilityId);
}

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

    public IReadOnlyList<AbilityId> AddTriggeredAbilitiesToCluster(EventProperties properties)
    {
        var abilities = abilityRepository.GetTriggeredAbilitiesByEvent(properties.TriggerEvent);
        var abilitiesTriggered = new List<AbilityId>();
        var triggerCluster = new TriggerCluster();
        foreach (var ability in abilities)
        {
            // Check ability's handler is in the correct location and its trigger condition is satisfied.
            if (!queryAbilityService.IsHandlerInLocation(ability) || !queryAbilityService.IsSatisfyCondition(ability, properties))
            {
                continue;
            }

            abilitiesTriggered.Add(ability.AbilityIdentifier);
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
}