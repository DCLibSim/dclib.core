namespace DCLib.Core.Rules.Services.Ability;

using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Types;

internal partial class AbilityService
{
    public OperationFunc? GetOperation(AbilityId abilityId)
    {
        return abilityRepository.GetOperation(abilityId);
    }
    
    public TargetFunc GetTarget(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)?.Target
               ?? ((_, _, _, _, _) => false);
    }

    public ValueFunc? GetValue(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)?.Value;
    }

    public AbilityTypeModifier GetAbilityTypeModifier(AbilityId abilityId)
    {
        return abilityRepository.GetAbilityTypeModifier(abilityId);
    }

    public void SetActivation(AbilityId abilityId, ConditionFunc activation)
    {
        abilityRepository.SetActivation(abilityId, activation);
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

    public void SetValue(AbilityId abilityId, ValueFunc? value)
    {
        abilityRepository.SetValue(abilityId, value);
    }
}