namespace DCLib.Core.Repositories.AbilityStackRepository;

using System.Collections.Generic;
using DCLib.Core.Game.Models;
using DCLib.Core.Repositories.AbilityStackRepository.Models;

internal interface IAbilityStackRepository
{
    public void AddToNextTriggerCluster(TriggerCluster triggerCluster);
    public bool AddTriggerClusterToAbilityStack();
    public (bool, IEnumerable<AbilityId>) GetTriggeredAbilitiesToActivate();
    public bool RemoveTriggeredAbility(AbilityId abilityId);
}