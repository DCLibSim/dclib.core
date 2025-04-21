namespace DCLib.Core.Services.AbilityService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.AbilityService.Models;


public sealed class AbilityService
{
    private readonly AbilitySet abilitySet;

    public AbilityService()
    {
        abilitySet = new();
    }

    public void AddAbility(Ability ability)
    {
        abilitySet.AddToSet(ability);
    }

    public IEnumerable<Ability> GetTriggeredAbilities(TriggerEvent triggerEvent)
    {
        
    }
}