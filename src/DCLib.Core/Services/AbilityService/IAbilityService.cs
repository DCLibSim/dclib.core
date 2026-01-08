namespace DCLib.Core.Services.AbilityService;

using System.Collections.Generic;
using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;

/// <summary>
/// A service used for performing publicly available actions to an ability.
/// </summary>
public interface IAbilityService
{
    public bool ActivateAbility(AbilityId abilityId);
    public bool ActivateTriggeredAbility(AbilityId abilityId);
    public StringIdentifier? GetAbilityDescription(AbilityId abilityId);
    public AbilityId? GetCurrentActivatingAbility();
    public Player GetHandlerPlayer(AbilityId abilityId);
}