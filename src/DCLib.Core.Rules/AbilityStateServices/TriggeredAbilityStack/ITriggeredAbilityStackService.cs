namespace DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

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
    /// Is considered 'triggering' an ability.
    /// </summary>
    /// <param name="properties">The properties of the triggering event.</param>
    /// <param name="cancellationToken">A cancellation token to observe while executing the event hooks.</param>
    /// <returns>A task containing the read-only list of abilities added to the cluster.</returns>
    public Task<IReadOnlyList<RegisteredAbility>> AddTriggeredAbilitiesToCluster(EventProperties properties, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the player and their triggered abilities ready for activation.
    /// </summary>
    /// <returns>A tuple containing the player and their activatable abilities.</returns>
    public (Player Player, IEnumerable<RegisteredAbility> Abilities) GetTriggeredAbilitiesToActivate();
    
    /// <summary>
    /// Activates a specific triggered ability from the stack.
    /// </summary>
    /// <param name="ability">The triggered ability to activate.</param>
    /// <returns>True if activation succeeded, false otherwise.</returns>
    public bool RemoveTriggeredAbilityFromStack(Ability ability);
}