namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Models;
using EffectFlagRepository.Models;
using Models;

internal partial class AbilityRepository
{
    public int CheckGlobalActivationCount(GlobalEffectGroup group)
    {
        return globalActivationCount.GetValueOrDefault(group, 0);
    }

    public int CheckHandlerActivationCount(HandlerEffectGroup group)
    {
        return abilityActivationCount.GetValueOrDefault(group, 0);
    }

    public RegisteredAbility? GetRegisteredAbilityById(AbilityId abilityId)
    {
        var activatedAbility = activatedAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
        if (activatedAbility is not null)
        {
            return activatedAbility;
        }

        var continuousAbility = continuousAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
        if (continuousAbility is not null)
        {
            return continuousAbility;
        }

        var triggeredAbility = triggeredAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
        if (triggeredAbility is not null)
        {
            return triggeredAbility;
        }

        var immediateAbility = immediateAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
        if (immediateAbility is not null)
        {
            return immediateAbility;
        }
        
        var digivolveAbility = digivolveAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
        return digivolveAbility;
    }

    public IEnumerable<RegisteredAbility> GetContinuousAbilities() => continuousAbilities;

    public IEnumerable<RegisteredAbility> GetDigivolutionAbilities() => digivolveAbilities;

    public IEnumerable<RegisteredAbility> GetSecurityAbilities() => securityAbilities;

    public IEnumerable<RegisteredAbility> GetCounterAbiilities() => counterAbilities;

    public IEnumerable<RegisteredAbility> GetManualAbilities() => activatedAbilities;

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

    public bool RegisterGlobalActivationCount(GlobalEffectGroup group, ResetInformation? resetInformation = null)
    {
        // Register the ability activation as 1, otherwise increment it if it has already been registered.
        if (!globalActivationCount.TryAdd(group, 1))
        {
            globalActivationCount[group] += 1;
        }
        
        // Set up the reset for this increment, if there is a reset value.
        if (resetInformation is null || resetInformation.ResetEvent <= 0)
        {
            return true;
        }

        // Add the countdown or reset the countdown.
        if (resetInformation.Countdown > 0 && !globalActivationResetCountdown.TryAdd(group, resetInformation.Countdown))
        {
            globalActivationResetCountdown[group] = resetInformation.Countdown;
        }
        
        // Set up the reset events for the global effect group.
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetInformation.ResetEvent & ev) > 0);
        foreach (var singleResetEvent in resetEvents)
        {
            if (globalActivationResets.TryAdd(singleResetEvent, [group]))
            {
                continue;
            }

            globalActivationResets[singleResetEvent].Add(group);
        }

        return true;
    }

    public bool RegisterHandlerActivationCount(HandlerEffectGroup group, ResetInformation? resetInformation = null)
    {
        // Register the ability activation as 1, otherwise increment it if it has already been registered.
        if (!abilityActivationCount.TryAdd(group, 1))
        {
            abilityActivationCount[group] += 1;
        }
        
        // Set up the reset for this increment, if there is a reset value.
        if (resetInformation is null || resetInformation.ResetEvent <= 0)
        {
            return true;
        }

        // Add the countdown or reset the countdown.
        if (resetInformation.Countdown > 0 && !abilityActivationResetCountdown.TryAdd(group, resetInformation.Countdown))
        {
            abilityActivationResetCountdown[group] = resetInformation.Countdown;
        }

        // Set up the reset events for the handler effect groups.
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetInformation.ResetEvent & ev) > 0);
        foreach (var singleResetEvent in resetEvents)
        {
            if (abilityActivationResets.TryAdd(singleResetEvent, [group]))
            {
                continue;
            }

            abilityActivationResets[singleResetEvent].Add(group);
        }

        return true;
    }
    
    public bool ResetActivationCounts(ResetEvent resetEvent)
    {
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetEvent & ev) > 0);
        var countWasReset = false;
        foreach (var singleResetEvent in resetEvents)
        {
            // Clone the lists.
            var instanceResets = abilityActivationResets.GetValueOrDefault(singleResetEvent, []).Where(ReduceResetHandlerCountdown);
            var globalResets = globalActivationResets.GetValueOrDefault(singleResetEvent, []).Where(ReduceResetGlobalCountdown);
            if (!instanceResets.Any() && !globalResets.Any())
            {
                continue;
            }
            
            var successfulInstanceReset = instanceResets.Select(ResetHandlerActivationCount);
            var successfulGlobalReset = globalResets.Select(ResetGlobalActivationCount);
            countWasReset = successfulInstanceReset.Any(b => b) || successfulGlobalReset.Any(b => b);

        }

        return countWasReset;

        bool ReduceResetHandlerCountdown(HandlerEffectGroup group)
        {
            var resetCountdown = abilityActivationResetCountdown.GetValueOrDefault(group, 0);
            if (resetCountdown <= 0)
            {
                return true;
            }

            abilityActivationResetCountdown[group] -= 1;
            return false;
        }

        bool ReduceResetGlobalCountdown(GlobalEffectGroup group)
        {
            var resetCountdown = globalActivationResetCountdown.GetValueOrDefault(group, 0);
            if (resetCountdown <= 0)
            {
                return true;
            }

            globalActivationResetCountdown[group] -= 1;
            return false;
        }
    }

    private bool ResetHandlerActivationCount(HandlerEffectGroup group)
    {
        // Remove the activation count entirely, and then remove all instances of the group because
        // groups should not mismatch with their reset events, or it's indicative of a greater issue.
        // As such we are ignoring said complexity and zero-ing it out.
        if (!abilityActivationCount.Remove(group))
        {
            return false;
        }
        
        // Remove the group's inclusion from any reset tracking.
        abilityActivationResetCountdown.Remove(group);
        foreach (var resetList in abilityActivationResets.Values)
        {
            resetList.Remove(group);
        }
        
        return true;
    }

    private bool ResetGlobalActivationCount(GlobalEffectGroup group)
    {
        // Remove the activation count entirely, and then remove all instances of the group because
        // groups should not mismatch with their reset events, or it's indicative of a greater issue.
        // As such we are ignoring said complexity and zero-ing it out.
        if (!globalActivationCount.Remove(group))
        {
            return false;
        }
        
        // Remove the group's inclusion from any reset tracking.
        globalActivationResetCountdown.Remove(group);
        foreach (var resetList in globalActivationResets.Values)
        {
            resetList.Remove(group);
        }
        
        return true;
    }
}
