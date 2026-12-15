namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Models;
using Abstractions.Types;
using DerivedAbilityServices.Activate.Models;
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

    public ExecutingProcedure? GetCurrentExecutingProcedure()
    {
        var procedure = executingProcedures.LastOrDefault();

        // An ability activated inside the procedure is the more recent context until it finishes.
        return procedure is not null && procedure.ActivationDepth >= currentlyActivatingAbilities.Count
            ? procedure
            : null;
    }

    public void PushExecutingProcedure(AbilityId? ability, Player player, Reason reason, TriggerEvent triggerEvent)
    {
        executingProcedures.Add(new ExecutingProcedure(ability, player, reason, triggerEvent, currentlyActivatingAbilities.Count));
    }

    public bool PopExecutingProcedure()
    {
        if (executingProcedures.Count == 0)
        {
            return false;
        }

        executingProcedures.RemoveAt(executingProcedures.Count - 1);
        return true;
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