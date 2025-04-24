namespace DCLib.Core.Services.AbilityService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.AbilityService.Models;

public sealed class AbilityService : IAbilityService
{
    private readonly AbilitySet abilitySet;

    private IEnumerable<Ability> activeContinuousAbilities = [];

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
        return abilitySet.TriggeredAbilities[triggerEvent];
    }

    public IEnumerable<Ability> GetImmediateAbilities(TriggerEvent triggerEvent)
    {
        return abilitySet.ImmediateAbilities[triggerEvent];
    }

    public IEnumerable<Ability> GetContinuousAbilities()
    {
        return abilitySet.ContinuousAbilities;
    }

    public void UpdateContinuousAbilities()
    {
        activeContinuousAbilities = abilitySet.ContinuousAbilities.Where(ab => ab.Condition(ab, ab.Handler!.Controller, [], null, null, null, null));
    }
}