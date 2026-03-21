namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using System.Collections.Generic;
using Abstractions.Models;
using Models;
using Types;

public interface IAbilityStackService
{
    public bool ActivateTriggeredAbility(AbilityId abilityId);

    public bool AddTriggerClusterToAbilityStack();

    public IReadOnlyList<AbilityId> AddTriggeredAbilitiesToCluster(EventProperties properties);

    public (Player Player, IEnumerable<AbilityId> Abilities) GetTriggeredAbilitiesToActivate();
}