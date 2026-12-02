namespace DCLib.Core.Rules.AbilityStateServices.Immediate;

using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using BaseQueryServices.Abilities;
using Models;
using Repositories.AbilityRepository;

internal sealed class ImmediateAbilityService : IImmediateAbilityService
{
    private IAbilityRepository abilityRepository;
    private IQueryAbilityService queryAbilityService;

    public ImmediateAbilityService(
        IAbilityRepository abilityRepository,
        IQueryAbilityService queryAbilityService)
    {
        this.abilityRepository = abilityRepository;
        this.queryAbilityService = queryAbilityService;
    }
    
    public IEnumerable<RegisteredAbility> GetTriggeredImmediateAbilities(EventProperties eventProperties)
    {
        return abilityRepository.GetImmediateAbilitiesByEvent(eventProperties.TriggerEvents)
            .Where(a => CanBeTriggered(a, eventProperties))
            // Immediate abilities cannot be activated, while they're currently already activating.
            // So skip these abilities for the trigger, as they won't finish activating until this interrupt stack layer has concluded.
            .Where(a => !abilityRepository.IsActivating(a.AbilityIdentifier));
    }
    
    private bool CanBeTriggered(RegisteredAbility registeredAbility, EventProperties eventProperties)
    {
        return queryAbilityService.IsHandlerInLocation(registeredAbility)
               && queryAbilityService.IsSatisfyCondition(registeredAbility, eventProperties)
               && IsFieldOrSatisfySingle(registeredAbility, eventProperties);
    }
    
    private bool IsFieldOrSatisfySingle(RegisteredAbility ability, EventProperties properties)
    {
        var handler = queryAbilityService.GetHandler(ability);
        return ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field)
               || handler.Match(
                   crd => properties.TargetCards.Contains(crd),
                   chr =>  properties.TargetCharacters.Contains(chr),
                   _ => false);
    }
}