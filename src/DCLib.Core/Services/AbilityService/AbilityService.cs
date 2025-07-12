namespace DCLib.Core.Services.AbilityService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.AbilityService.Models;

internal sealed class AbilityService : IAbilityService
{
    private readonly AbilitySet abilitySet;

    private IEnumerable<Ability> activeContinuousAbilities = [];

    private readonly List<Ability> pendingTriggerAbilities = [];

    private readonly List<Ability> pendingImmediateAbilities = [];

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

    public IEnumerable<Ability> GetContinuousAbilities()
    {
        return activeContinuousAbilities;
    }

    public IEnumerable<Ability> PopImmediateAbilities()
    {
        var triggeredAbilities = pendingImmediateAbilities.ToList();
        pendingImmediateAbilities.Clear();
        return triggeredAbilities;
    }

    public IEnumerable<Ability> PopTriggeredAbilities()
    {
        var triggeredAbilities = pendingTriggerAbilities.ToList();
        pendingTriggerAbilities.Clear();
        return triggeredAbilities;
    }

    public void TriggerAbilitiesByEvent(TriggerEvent triggerEvent, EventProperties triggerParameters)
    {
        var triggeredAbilities = abilitySet.TriggeredAbilities[triggerEvent]
            .Where(ab => FilterTriggeredAbilities(ab, triggerEvent, triggerParameters))
            .Except(pendingTriggerAbilities);
        pendingTriggerAbilities.AddRange(triggeredAbilities);
    }

    public void TriggerImmediateAbilitiesByEvent(TriggerEvent triggerEvent, EventProperties triggerParameters)
    {
        var triggeredAbilities = abilitySet.ImmediateAbilities[triggerEvent]
            .Where(ab => FilterTriggeredAbilities(ab, triggerEvent, triggerParameters))
            .Except(pendingImmediateAbilities);
        pendingImmediateAbilities.AddRange(triggeredAbilities);
    }

    public void UpdateContinuousAbilities()
    {
        activeContinuousAbilities = abilitySet.ContinuousAbilities.Where(ab => FilterAbilities(ab));
    }

    private static bool FilterAbilities(Ability ability, TriggerEvent? triggerEvent = null, EventProperties? conditionParameters = null)
    {
        // All inherited abilities must be a digivolution card to be an active ability to get triggered.
        if (ability.AbilityTypeModifier is AbilityTypeModifier.Inherited && ability.Source.CardLocation != Location.DigivolutionCard)
        {
            return false;
        }

        // For all non-inherited abilities, it checks the location of the ability.
        if (ability.AbilityTypeModifier is not AbilityTypeModifier.Inherited && (ability.Location & ability.Source.CardLocation) == 0)
        {
            return false;
        }

        if (conditionParameters is null)
        {
            return ability.Condition(ability, ability.GetHandlerPlayer(), [], null, null, null, null);
        }

        return ability.Condition(ability, ability.GetHandlerPlayer(), conditionParameters.Targets, conditionParameters.TargetPlayer, triggerEvent, conditionParameters.ReasonAbility, conditionParameters.ReasonPlayer);
    }

    public static bool FilterTriggeredAbilities(Ability ability, TriggerEvent triggerEvent, EventProperties conditionParameters)
    {
        // A triggered ability that is not a field effect must be affected by the event directly.
        if (((ability.AbilityTypeModifier & AbilityTypeModifier.Field) == AbilityTypeModifier.None) && conditionParameters.Targets.Contains(ability.Handler))
        {
            return false;
        }

        return FilterAbilities(ability, triggerEvent, conditionParameters);
    }
}
