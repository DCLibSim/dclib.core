namespace DCLib.Core.Repositories.AbilityStackRepository;

using System.Collections.Generic;
using DCLib.Core.Game.Models;
using DCLib.Core.Repositories.AbilityStackRepository.Models;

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
        if (nextTriggerCluster is null)
        {
            return false;
        }

        pendingActivationAbilities.AddLast(nextTriggerCluster);
        return true;
    }

    public (bool, IEnumerable<AbilityId>) GetTriggeredAbilitiesToActivate()
    {
        if (pendingActivationAbilities.Count == 0 || pendingActivationAbilities.Last is null)
        {
            return (false, []);
        }

        var currentTriggerCluster = pendingActivationAbilities.Last.Value;
        return currentTriggerCluster.IsTurnPlayerChoice
            ? (currentTriggerCluster.IsTurnPlayerChoice, currentTriggerCluster.TurnPlayerAbilities.Select(a => a.Ability.AbilityIdentifier))
            : (currentTriggerCluster.IsTurnPlayerChoice, currentTriggerCluster.OpponentAbilities.Select(a => a.Ability.AbilityIdentifier));
    }

    public bool RemoveTriggeredAbility(AbilityId abilityId)
    {
        if (pendingActivationAbilities.Count == 0 || pendingActivationAbilities.Last is null)
        {
            return false;
        }

        var currentTriggerClaster = pendingActivationAbilities.Last.Value;
        return currentTriggerClaster.RemoveAbility(abilityId);
    }
}
