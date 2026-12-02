namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Models;

internal partial class AbilityRepository
{
    public AbilityId? GetCurrentlyActivatingAbility()
    {
        if (currentlyActivatingAbilities.Count == 0)
        {
            return null;
        }
        
        return currentlyActivatingAbilities.LastOrDefault();
    }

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