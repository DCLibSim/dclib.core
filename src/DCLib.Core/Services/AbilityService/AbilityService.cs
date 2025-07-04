namespace DCLib.Core.Services.AbilityService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.AbilityService.Models;

internal sealed class AbilityService : IAbilityService
{
    private readonly AbilitySet abilitySet;

    private IEnumerable<Ability> activeContinuousAbilities = [];

    public AbilityService()
    {
        abilitySet = new();
    }

    public void AddAbility(Ability ability)
    {
        if (ability.Handler is null)
        {
            return;
        }

        abilitySet.AddToSet(ability);
    }

    public IEnumerable<Ability> GetTriggeredAbilities(TriggerEvent triggerEvent, IEnumerable<GameCard> targets, Player targetPlayer, Ability? reasonAbility, Player? reasonPlayer)
    {
        return abilitySet.TriggeredAbilities[triggerEvent].Where(ab => ab.Condition(ab, ab.HandlerPlayer!.Value, targets, targetPlayer, triggerEvent, reasonAbility, reasonPlayer ?? reasonAbility?.HandlerPlayer));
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