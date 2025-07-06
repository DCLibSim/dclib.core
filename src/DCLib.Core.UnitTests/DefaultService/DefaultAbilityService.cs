namespace DCLib.Core.UnitTests.DefaultService;

using System.Collections.Generic;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.AbilityService.Models;

internal sealed class DefaultAbilityService : IAbilityService
{
    public void AddAbility(Ability ability)
    {
    }
    
    public IEnumerable<Ability> PopTriggeredAbilities()
    {
        return [];
    }

    public void TriggerAbilitiesByEvent(TriggerEvent triggerEvent, EventProperties eventProperties)
    {
    }
}
