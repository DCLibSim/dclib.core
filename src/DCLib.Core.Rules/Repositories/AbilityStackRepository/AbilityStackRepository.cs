namespace DCLib.Core.Rules.Repositories.AbilityStackRepository;

using System.Collections.Generic;
using Abstractions.Models;
using Models;
using DCLib.Core.Rules.Models;

internal sealed class AbilityStackRepository : IAbilityStackRepository
{
    private readonly LinkedList<TriggerCluster> pendingActivationAbilities = new();

    private TriggerCluster? nextTriggerCluster;

    public void AddToNextTriggerCluster(TriggerCluster triggerCluster)
    {
        if (nextTriggerCluster is null)
        {
            nextTriggerCluster = triggerCluster;
            return;
        }

        nextTriggerCluster.TurnPlayerAbilities.AddRange(triggerCluster.TurnPlayerAbilities);
        nextTriggerCluster.OpponentAbilities.AddRange(triggerCluster.OpponentAbilities);
    }

    public bool AddTriggerClusterToAbilityStack()
    {
        if (nextTriggerCluster is null || nextTriggerCluster.IsEmpty())
        {
            return false;
        }

        pendingActivationAbilities.AddLast(nextTriggerCluster);
        return true;
    }

    public (bool, IEnumerable<RegisteredAbility>) GetTriggeredAbilitiesToActivate()
    {
        if (pendingActivationAbilities.Count == 0 || pendingActivationAbilities.Last is null)
        {
            return (false, []);
        }

        var currentTriggerCluster = pendingActivationAbilities.Last.Value;
        return currentTriggerCluster.IsTurnPlayerChoice
            ? (currentTriggerCluster.IsTurnPlayerChoice, currentTriggerCluster.TurnPlayerAbilities.Select(a => a.Ability))
            : (currentTriggerCluster.IsTurnPlayerChoice, currentTriggerCluster.OpponentAbilities.Select(a => a.Ability));
    }

    public bool RemoveTriggeredAbility(AbilityId abilityId)
    {
        if (pendingActivationAbilities.Count == 0 || pendingActivationAbilities.Last is null)
        {
            return false;
        }

        var currentTriggerCluster = pendingActivationAbilities.Last.Value;
        return currentTriggerCluster.RemoveAbility(abilityId);
    }
}
