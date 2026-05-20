namespace DCLib.Core.Rules.Repositories.AbilityStackRepository.Models;

using Abstractions.Models;

/// <summary>
/// Represents a set of abilities that were triggered together.
/// </summary>
internal sealed record TriggerCluster
{
    /// <summary>
    /// A list of abilities that the turn player can choose to activate in any order
    /// when the cluster is being selected from.
    /// </summary>
    public List<TriggeredAbility> TurnPlayerAbilities { get; init; } = [];

    /// <summary>
    /// A list of abilities that the turn player's opponent can choose to activate in any order
    /// when the cluster is being selected from.
    /// </summary>
    public List<TriggeredAbility> OpponentAbilities { get; init; } = [];

    /// <summary>
    /// If the turn player should be choosing the next ability.
    /// </summary>
    public bool IsTurnPlayerChoice => TurnPlayerAbilities.Count > 0;

    /// <summary>
    /// Removes the next ability from the trigger cluster.
    /// </summary>
    /// <param name="abilityId">The ability to remove from the cluster.</param>
    /// <returns>If an ability was removed.</returns>
    public bool RemoveAbility(AbilityId abilityId)
    {
        return IsTurnPlayerChoice
            ? TurnPlayerAbilities.RemoveAll(a => a.Ability.AbilityIdentifier == abilityId) > 0
            : OpponentAbilities.RemoveAll(a => a.Ability.AbilityIdentifier == abilityId) > 0;
    }

    public bool IsEmpty()
    {
        return TurnPlayerAbilities.Count == 0 && OpponentAbilities.Count == 0;
    }
}