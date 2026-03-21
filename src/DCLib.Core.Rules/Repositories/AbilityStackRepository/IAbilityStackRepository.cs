namespace DCLib.Core.Rules.Repositories.AbilityStackRepository;

using System.Collections.Generic;
using Abstractions.Models;
using Models;

internal interface IAbilityStackRepository
{
    public void AddToNextTriggerCluster(TriggerCluster triggerCluster);
    public bool AddTriggerClusterToAbilityStack();
    public (bool, IEnumerable<AbilityId>) GetTriggeredAbilitiesToActivate();
    public bool RemoveTriggeredAbility(AbilityId abilityId);
}