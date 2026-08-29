namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using DCLib.Core.Rules.Models;
using EffectFlagRepository.Models;

internal partial class AbilityRepository
{
    public int CheckGlobalActivationCount(GlobalEffectGroup group) => activationCountRepository.GetGlobalEffectFlag(group);

    public int CheckHandlerActivationCount(HandlerEffectGroup group) => activationCountRepository.GetEffectFlag(group);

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

    public bool RegisterGlobalActivationCount(GlobalEffectGroup group, ResetInformation? resetInformation = null) =>
        activationCountRepository.RegisterGlobalEffectFlag(group, resetInformation);

    public bool RegisterHandlerActivationCount(HandlerEffectGroup group, ResetInformation? resetInformation = null) =>
        activationCountRepository.RegisterEffectFlag(group, resetInformation);

    public bool ResetActivationCounts(ResetEvent resetEvent) =>
        activationCountRepository.ResetEffectFlags(resetEvent);
    
    public bool ResetActivationCountsForHandlers(IEnumerable<AbilityHandler> handlers, ResetEvent resetEvent) =>
        activationCountRepository.ResetEffectFlagsForHandlers(handlers, resetEvent);
}
