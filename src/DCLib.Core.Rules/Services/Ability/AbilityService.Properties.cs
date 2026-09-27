namespace DCLib.Core.Rules.Services.Ability;

using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Models;

internal partial class AbilityService
{
    public OperationFunc? GetOperation(RegisteredAbility ability)
    {
        return ability.Operation;
    }
    
    public TargetFunc GetTarget(RegisteredAbility ability)
    {
        return ability.Target;
    }

    public ValueFunc? GetValue(RegisteredAbility ability)
    {
        return ability.Value;
    }

    public IEnumerable<RegisteredAbility> GetAbilitiesRegisteredToHandler(AbilityHandler handler)
    {
        // Call this to force a refresh of the continuous abilities.
        appliedEffectService.GetActiveContinuousAbilities();
        return queryAbilityService.GetAbilitiesRegisteredToHandler(handler);
    }

    public AbilityTypeModifier GetAbilityTypeModifier(RegisteredAbility ability)
    {
        return ability.AbilityTypeModifier;
    }

    public void SetActivation(AbilityId abilityId, ConditionFunc activation)
    {
        abilityRepository.SetActivation(abilityId, activation);
    }

    public void SetActivationLimit(AbilityId abilityId, ActivationCountLimit? value)
    {
        abilityRepository.SetActivationLimit(abilityId, value);
    }

    public void SetCondition(AbilityId abilityId, ConditionFunc condition)
    {
        abilityRepository.SetCondition(abilityId, condition);
    }

    public void SetAbilityTypeModifier(AbilityId abilityId, AbilityTypeModifier modifier)
    {
        abilityRepository.SetAbilityTypeModifier(abilityId, modifier);
    }

    public void SetDescription(AbilityId abilityId, StringIdentifier? description)
    {
        abilityRepository.SetDescription(abilityId, description);
    }

    public void SetEffect(AbilityId abilityId, AppliedEffect effect)
    {
        abilityRepository.SetEffect(abilityId, effect);
    }

    public void SetLocation(AbilityId abilityId, Location location)
    {
        abilityRepository.SetLocation(abilityId, location);
    }

    public void SetOperation(AbilityId abilityId, OperationAction? operation)
    {
        OperationFunc? opFunc = operation is null ? null :
            (ability, user, cards, characters, player, reasonAbility, reasonPlayer) =>
            {
                operation(ability, user, cards, characters, player, reasonAbility, reasonPlayer);
                return 0;
            };
        abilityRepository.SetOperation(abilityId, opFunc);
    }

    public void SetOperation(AbilityId abilityId, OperationFunc? operation)
    {
        abilityRepository.SetOperation(abilityId, operation);
    }

    public void SetTarget(AbilityId abilityId, TargetFunc target)
    {
        abilityRepository.SetTarget(abilityId, target);
    }

    public void SetTargetLocation(AbilityId abilityId, Location playerLocation, Location opponentLocation)
    {
        abilityRepository.SetTargetLocation(abilityId,  playerLocation, opponentLocation);
    }

    public void SetValue(AbilityId abilityId, ValueFunc? value)
    {
        abilityRepository.SetValue(abilityId, value);
    }
}