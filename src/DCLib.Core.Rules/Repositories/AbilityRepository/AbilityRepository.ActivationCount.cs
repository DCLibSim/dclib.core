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
        return activatedAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? continuousAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? triggeredAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? immediateAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? procedureAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? securityAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? counterAbilities.FirstOrDefault(a => a.AbilityIdentifier == abilityId)
               ?? eventHooks.FirstOrDefault(a => a.AbilityIdentifier == abilityId);
    }

    public IEnumerable<RegisteredAbility> GetContinuousAbilities() => continuousAbilities;

    public IEnumerable<RegisteredAbility> GetSecurityAbilities() => securityAbilities;

    public IEnumerable<RegisteredAbility> GetManualAbilities() => activatedAbilities;

    public IEnumerable<RegisteredAbility> GetProcedureAbilities() => procedureAbilities;

    public IEnumerable<RegisteredAbility> GetCounterAbiilities() => counterAbilities;

    public IEnumerable<RegisteredAbility> GetEventHooksByEvent(params IEnumerable<TriggerEvent> triggerEvents)
    {
        return triggerEvents.SelectMany(triggerEvent => eventHooks[triggerEvent]).Distinct();
    }

    public IEnumerable<RegisteredAbility> GetTriggeredAbilitiesByEvent(params IEnumerable<TriggerEvent> triggerEvents)
    {
        return triggerEvents.SelectMany(triggerEvent => triggeredAbilities[triggerEvent]).Distinct();
    }

    public IEnumerable<RegisteredAbility> GetImmediateAbilitiesByEvent(params IEnumerable<TriggerEvent> triggerEvents)
    {
        return triggerEvents.SelectMany(triggerEvent => immediateAbilities[triggerEvent]).Distinct();
    }

    public bool RegisterGlobalActivationCount(GlobalEffectGroup group, ResetInformation? resetInformation = null) =>
        activationCountRepository.RegisterGlobalEffectFlag(group, resetInformation);

    public bool RegisterHandlerActivationCount(HandlerEffectGroup group, ResetInformation? resetInformation = null, GameCharacterId? attachedCharacter = null)
    {
        if (attachedCharacter is not null)
        {
            // If there is an attached character, we should register its activation count in addition.
            var groupList = additionalActivationCountResetsByCharacter.GetValueOrDefault(attachedCharacter.Value) ?? [];
            groupList.Add(group);
            additionalActivationCountResetsByCharacter[attachedCharacter.Value] = groupList;
        }
        
        return activationCountRepository.RegisterEffectFlag(group, resetInformation);
    }

    public bool ResetActivationCounts(ResetEvent resetEvent) =>
        activationCountRepository.ResetEffectFlags(resetEvent);

    public bool ResetActivationCountForHandlerGroup(HandlerEffectGroup handlerEffectGroup) =>
        activationCountRepository.ResetHandlerEffectGroup(handlerEffectGroup);

    public bool ResetActivationCountsForHandlers(IEnumerable<AbilityHandler> handlers, ResetEvent resetEvent)
    {
        // Reset all additionally attached activation counts to the characters (for top card, inherited, and link effects).
        var characters = handlers
            .Where(h => h.IsCharacter)
            .Select(h => h.AsCharacter);
        var results = characters.SelectMany(c => additionalActivationCountResetsByCharacter.GetValueOrDefault(c, []))
            .Select(activationCountRepository.ResetHandlerEffectGroup);
        
        // Reset all handlers by default.
        return activationCountRepository.ResetEffectFlagsForHandlers(handlers, resetEvent) || results.Any(r => r);
    }
}
