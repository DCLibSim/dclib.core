namespace DCLib.Core.Services.AbilityService;

using System.Collections.Generic;
using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Services.AbilityService.Models;

internal interface IAbilityStackService
{
    public bool ActivateTriggeredAbility(AbilityId abilityId);

    public bool AddTriggerClusterToAbilityStack();

    public IReadOnlyList<AbilityId> AddTriggeredAbilitiesToCluster(EventProperties properties);

    public (Player Player, IEnumerable<AbilityId> Abilities) GetTriggeredAbilitiesToActivate();
}