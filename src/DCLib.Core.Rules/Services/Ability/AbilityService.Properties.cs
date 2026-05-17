namespace DCLib.Core.Rules.Services.Ability;

using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Types;

internal partial class AbilityService
{
    public ContinuousTargetFunc GetTarget(AbilityId abilityId)
    {
        return abilityRepository.GetRegisteredAbilityById(abilityId)?.Target
               ?? ((_, _, _, _, _) => false);
    }

    public Func<AbilityId, int>? GetValue(AbilityId ability)
    {
        return abilityRepository.GetRegisteredAbilityById(ability)?.Value;
    }

    public void SetActivation(AbilityId abilityId, ConditionFunc activation)
    {
        abilityRepository.SetActivation(abilityId, activation);
    }

    public void SetCondition(AbilityId abilityId, ConditionFunc condition)
    {
        abilityRepository.SetCondition(abilityId, condition);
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

    public void SetOperation(AbilityId abilityId, OperationFunc? operation)
    {
        abilityRepository.SetOperation(abilityId, operation);
    }

    public void SetTarget(AbilityId abilityId, ContinuousTargetFunc target)
    {
        abilityRepository.SetTarget(abilityId, target);
    }

    public void SetValue(AbilityId abilityId, Func<int>? value)
    {
        abilityRepository.SetValue(abilityId, value);
    }
}