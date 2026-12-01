namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Models;

internal partial class AbilityRepository
{
    public RegisteredAbility? GetRegisteredAbilityById(AbilityId abilityId)
    {
        return activatedAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? continuousAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? triggeredAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? immediateAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? procedureAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? securityAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? counterAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? eventHooks.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
    }

    public AbilityId? GetCurrentlyActivatingAbility()
    {
        if (currentlyActivatingAbilities.Count == 0)
        {
            return null;
        }
        
        return currentlyActivatingAbilities.LastOrDefault();
    }

    public IEnumerable<RegisteredAbility> GetContinuousAbilities() => continuousAbilities;

    public IEnumerable<RegisteredAbility> GetSecurityAbilities() => securityAbilities;

    public IEnumerable<RegisteredAbility> GetManualAbilities() => activatedAbilities;

    public IEnumerable<RegisteredAbility> GetProcedureAbilities() => procedureAbilities;

    public IEnumerable<RegisteredAbility> GetCounterAbiilities() => counterAbilities;

    public IEnumerable<RegisteredAbility> GetEventHooksByEvent(TriggerEvent triggerEvent)
    {
        return eventHooks[triggerEvent];
    }

    public IEnumerable<RegisteredAbility> GetTriggeredAbilitiesByEvent(TriggerEvent triggerEvent)
    {
        return triggeredAbilities[triggerEvent];
    }

    public IEnumerable<RegisteredAbility> GetImmediateAbilitiesByEvent(TriggerEvent triggerEvent)
    {
        return immediateAbilities[triggerEvent];
    }
    
    public bool IsActivating(AbilityId ability)
    {
        return currentlyActivatingAbilities.Contains(ability);
    }

    public bool SetActivating(RegisteredAbility ability, bool isActivating)
    {
        // If the ability is to be set as not activating, we remove it from the list of currently activating abilities
        if (!isActivating)
        {
            return currentlyActivatingAbilities.Remove(ability.AbilityIdentifier);
        }
        
        // If the ability is to be set as activating, we add it to the list of currently activating abilities.
        if (currentlyActivatingAbilities.Contains(ability.AbilityIdentifier))
        {
            return false;
        }

        currentlyActivatingAbilities.Add(ability.AbilityIdentifier);
        return true;
    }
}