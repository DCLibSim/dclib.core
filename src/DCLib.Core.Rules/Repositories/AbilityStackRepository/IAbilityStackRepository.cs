namespace DCLib.Core.Rules.Repositories.AbilityStackRepository;

using System.Collections.Generic;
using Abstractions.Models;
using DCLib.Core.Rules.Models;
using Models;

/// <summary>
/// A repository for keeping track of the abilities triggered.
/// </summary>
/// <remarks>The ability stack repository is not tracked, because generally abilities do not track the stack for applied effects.</remarks>
internal interface IAbilityStackRepository
{
    /// <summary>
    /// Merges the trigger cluster into the next trigger cluster.
    /// </summary>
    /// <param name="triggerCluster">A set of abilities that have been triggered.</param>
    public void AddToNextTriggerCluster(TriggerCluster triggerCluster);
    
    /// <summary>
    /// Adds the next trigger cluster to the ability stack as the highest priority.
    /// </summary>
    /// <returns>If a trigger clustered wasn't empty and was added.</returns>
    public bool AddTriggerClusterToAbilityStack();
    
    /// <summary>
    /// Gets all abilities registered to the trigger cluster with the highest priority.
    /// </summary>
    /// <returns>
    /// If it's the turn player's turn to choose, and the abilities the currently resolving player can choose from.
    /// </returns>
    public (bool, IEnumerable<RegisteredAbility>) GetTriggeredAbilitiesToActivate();
    
    /// <summary>
    /// Removes a triggered ability from the trigger cluster with the highest priority.
    /// </summary>
    /// <param name="abilityId">The ability that has been resolved.</param>
    /// <returns>If the ability was removed or could be removed.</returns>
    public bool RemoveTriggeredAbility(AbilityId abilityId);
}