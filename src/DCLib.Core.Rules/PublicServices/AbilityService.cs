namespace DCLib.Core.Rules.PublicServices;

using AbilityActivationService.Activate;
using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Repositories.AbilityRepository;
using Repositories.GameCharacterRepository;

internal sealed class AbilityService : IAbilityService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IGameCharacterRepository gameCharacterRepository;

    public AbilityService(IAbilityRepository abilityRepository, IAbilityActivateService abilityActivateService, IGameCharacterRepository gameCharacterRepository)
    {
        this.abilityRepository = abilityRepository;
        this.abilityActivateService = abilityActivateService;
        this.gameCharacterRepository = gameCharacterRepository;
    }

    public AbilityId CreateAbility(AbilityHandler sourceId)
    {
        return sourceId.Match(
            onCard: abilityRepository.CreateAbility,
            onCharacter: character => abilityRepository.CreateAbility(character, gameCharacterRepository.GetTopCard(character)!.Value),
            onPlayer: player => abilityRepository.CreateAbility(player, abilityActivateService.GetCurrentlyActivatingAbility()!.OriginalSource)
        );
    }

    public AbilityTypeModifier GetAbilityTypeModifier(AbilityId abilityId) => abilityRepository.GetAbilityTypeModifier(abilityId);
    
    public AbilityHandler? GetHandler(AbilityId abilityId) => abilityRepository.GetHandler(abilityId);

    public TargetFunc? GetTarget(AbilityId abilityId) => abilityRepository.GetTarget(abilityId);

    public void RegisterAbility(AbilityId abilityId, AbilityHandler handler) => abilityRepository.RegisterAbility(abilityId, handler);

    public void SetAbilityType(AbilityId abilityId, AbilityType abilityType) => abilityRepository.SetAbilityType(abilityId, abilityType);

    public void SetAbilityTypeModifier(AbilityId abilityId, AbilityTypeModifier abilityTypeModifier) =>
        abilityRepository.SetAbilityTypeModifier(abilityId, abilityTypeModifier);

    public void SetActivation(AbilityId abilityId, ConditionFunc func) => abilityRepository.SetActivation(abilityId, func);

    public void SetCondition(AbilityId abilityId, ConditionFunc func) => abilityRepository.SetCondition(abilityId, func);

    public void SetEffect(AbilityId abilityId, AppliedEffect appliedEffect) => abilityRepository.SetEffect(abilityId, appliedEffect);

    public void SetEvent(AbilityId abilityId, TriggerEvent triggerEvent) => abilityRepository.SetEvent(abilityId, triggerEvent);

    public void SetLocation(AbilityId abilityId, Location location) => abilityRepository.SetLocation(abilityId, location);
    
    public void SetMandatoryWhen(AbilityId abilityId, ConditionFunc func) => abilityRepository.SetMandatoryWhen(abilityId, func);

    public void SetOperation(AbilityId abilityId, OperationFunc func) => abilityRepository.SetOperation(abilityId, func);

    public void SetOperation(AbilityId abilityId, OperationAction func) =>
        abilityRepository.SetOperation(abilityId,
            (a, b, c, d, e, f, g) =>
            {
                func(a, b, c, d, e, f, g);
                return Task.FromResult(1);
            });

    public void SetReasonModifier(AbilityId abilityId, Reason reasonModifier) => abilityRepository.SetReasonModifier(abilityId, reasonModifier);
    
    public void SetResetInformation(AbilityId abilityId, ResetEvent resetEvent, int countdown)
    {
        abilityRepository.SetResetInformation(abilityId, new ResetInformation(resetEvent, countdown));
    }

    public void SetTarget(AbilityId abilityId, TargetFunc func) => abilityRepository.SetTarget(abilityId, func);

    public void SetTargetLocation(AbilityId abilityId, Location playerLocation, Location opponentLocation) =>
        abilityRepository.SetTargetLocation(abilityId, playerLocation, opponentLocation);

    public void SetValue(AbilityId abilityId, ValueFunc func) => abilityRepository.SetValue(abilityId, func);
}