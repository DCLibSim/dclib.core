namespace DCLib.Core.Repositories.AbilityStackRepository;

using System.Collections.Generic;
using DCLib.Core.Game.Models;
using DCLib.Core.Repositories.AbilityStackRepository.Models;

internal interface IAbilityStackRepository
{
    void AddToNextTriggerCluster(TriggerCluster triggerCluster);
    bool AddTriggerClusterToAbilityStack();
    (bool, IEnumerable<AbilityId>) GetTriggeredAbilitiesToActivate();
    bool RemoveTriggeredAbility(AbilityId abilityId);
}