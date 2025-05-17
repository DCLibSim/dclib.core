namespace DCLib.Core.UnitTests.DefaultService;

using System.Collections.Generic;
using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.AbilityService;


internal sealed class DefaultAbilityService : IAbilityService
{
    public void AddAbility(Ability ability)
    {
    }

    public IEnumerable<Ability> GetTriggeredAbilities(TriggerEvent triggerEvent, IEnumerable<GameCard> targets, Player targetPlayer, Ability? reasonAbility, Player? reasonPlayer)
    {
        return [];
    }
}
