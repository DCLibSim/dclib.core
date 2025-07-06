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
        if (ability.Handler is null && ability.HandlerPlayer is null)
        {
            return;
        }

        abilitySet.AddToSet(ability);
    }

    public IEnumerable<Ability> GetActivatedAbilities()
    {
        return abilitySet.ActivatedAbilities.Where(ab => FilterAbilities(ab));
    }

    public IEnumerable<Ability> GetTriggeredAbilities(TriggerEvent triggerEvent, TriggerParameters triggerParameters)
    {
        return abilitySet.TriggeredAbilities[triggerEvent].Where(ab => FilterAbilities(ab, triggerEvent, triggerParameters));
    }

    public IEnumerable<Ability> GetImmediateAbilities(TriggerEvent triggerEvent, TriggerParameters triggerParameters)
    {
        return abilitySet.ImmediateAbilities[triggerEvent].Where(ab => FilterAbilities(ab, triggerEvent, triggerParameters));
    }

    public IEnumerable<Ability> GetContinuousAbilities()
    {
        return activeContinuousAbilities;
    }

    public void UpdateContinuousAbilities()
    {
        activeContinuousAbilities = abilitySet.ContinuousAbilities.Where(ab => ab.Condition(ab, ab.Handler!.Controller, [], null, null, null, null));
    }

    private static bool FilterAbilities(Ability ability, TriggerEvent? triggerEvent = null, TriggerParameters? conditionParameters = null)
    {
        // All inherited abilities must be a digivolution card to be an active ability to get triggered.
        if (ability.AbilityTypeModifier == AbilityTypeModifier.Inherited && ability.Source.CardLocation != Location.DigivolutionCard)
        {
            return false;
        }

        // For all non-inherited abilities, it checks the location of the ability.
        if (ability.AbilityTypeModifier != AbilityTypeModifier.Inherited && (ability.Location & ability.Source.CardLocation) == 0)
        {
            return false;
        }

        if (conditionParameters is null)
        {
            return ability.Condition(ability, ability.GetHandlerPlayer(), [], null, null, null, null);
        }

        return ability.Condition(ability, ability.GetHandlerPlayer(), conditionParameters.Targets, conditionParameters.TargetPlayer, triggerEvent, conditionParameters.ReasonAbility, conditionParameters.ReasonPlayer);
    }
}
