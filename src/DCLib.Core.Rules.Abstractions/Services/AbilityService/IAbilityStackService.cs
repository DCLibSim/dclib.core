namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Manages the stack of triggered abilities, handling activation order and clustering for game events.
/// </summary>
public interface IAbilityStackService
{
    /// <summary>
    /// Activates a specific triggered ability from the stack.
    /// </summary>
    /// <param name="abilityId">The ID of the triggered ability to activate.</param>
    /// <returns>True if activation succeeded, false otherwise.</returns>
    public bool ActivateTriggeredAbility(AbilityId abilityId);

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
}