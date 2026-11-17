namespace DCLib.Core.Rules.PublicServices;

using AbilityActivationService.Activate;
using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using BaseQueryServices.Abilities;
using Repositories.AbilityRepository;
using Repositories.GameCharacterRepository;

internal sealed class AbilityService : IAbilityService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IQueryAbilityService queryAbilityService;

    public AbilityService(
        IAbilityRepository abilityRepository,
        IAbilityActivateService abilityActivateService,
        IGameCharacterRepository gameCharacterRepository,
        IQueryAbilityService queryAbilityService)
    {
        this.abilityRepository = abilityRepository;
        this.abilityActivateService = abilityActivateService;
        this.gameCharacterRepository = gameCharacterRepository;
        this.queryAbilityService = queryAbilityService;
    }

    public AbilityId CreateAbility(AbilityHandler sourceId)
    {
        return sourceId.Match(
            onCard: abilityRepository.CreateAbility,
            onCharacter: character => abilityRepository.CreateAbility(character, gameCharacterRepository.GetTopCard(character)!.Value),
            onPlayer: player => abilityRepository.CreateAbility(player, abilityActivateService.GetCurrentlyActivatingAbility()!.OriginalSource)
        );
    }

    public AbilityKeyword GetKeyword(AbilityId abilityId) => (AbilityKeyword) abilityRepository.GetCategoryKeywordAbility(abilityId);

    public void SetKeyword(AbilityId abilityId, AbilityKeyword keyword) =>
        abilityRepository.SetCategoryKeywordAbility(abilityId, (uint) keyword);

    public EffectKeyword GetKeywordAction(AbilityId abilityId) => (EffectKeyword) abilityRepository.GetCategoryKeywordEffect(abilityId);

    public void SetKeywordAction(AbilityId abilityId, EffectKeyword keywordAction) =>
        abilityRepository.SetCategoryKeywordEffect(abilityId, (uint) keywordAction);

    public bool IsKeyword(AbilityId abilityId, AbilityKeyword keyword) =>
        queryAbilityService.IsKeyword(queryAbilityService.GetAbilityById(abilityId), keyword);

    public bool HasKeywordAction(AbilityId abilityId, EffectKeyword keywordAction) =>
        queryAbilityService.HasKeywordAction(queryAbilityService.GetAbilityById(abilityId), keywordAction);

    public IReadOnlyList<AbilityId> GetAbilitiesForCharacterWithKeyword(GameCharacterId character, AbilityKeyword keyword) =>
        queryAbilityService.GetAbilitiesForCharacterWithKeyword(character, keyword)
            .Select(ability => ability.AbilityIdentifier)
            .ToList();

    public IReadOnlyList<AbilityId> GetAbilitiesForCharacterWithKeywordAction(GameCharacterId character, EffectKeyword keywordAction) =>
        queryAbilityService.GetAbilitiesForCharacterWithKeywordAction(character, keywordAction)
            .Select(ability => ability.AbilityIdentifier)
            .ToList();

    public Timing GetTiming(AbilityId abilityId) => (Timing) abilityRepository.GetCategoryTiming(abilityId);

    public void SetTiming(AbilityId abilityId, Timing timing) => abilityRepository.SetCategoryTiming(abilityId, (uint) timing);

    public bool HasTiming(AbilityId abilityId, Timing timing) =>
        queryAbilityService.HasTiming(queryAbilityService.GetAbilityById(abilityId), timing);

    public IReadOnlyList<AbilityId> GetAbilitiesForCharacterWithTiming(GameCharacterId character, Timing timing) =>
        queryAbilityService.GetAbilitiesForCharacterWithTiming(character, timing)
            .Select(ability => ability.AbilityIdentifier)
            .ToList();

    public AbilityTypeModifier GetAbilityTypeModifier(AbilityId abilityId) => abilityRepository.GetAbilityTypeModifier(abilityId);
    
    public AbilityHandler? GetHandler(AbilityId abilityId) =>
        queryAbilityService.GetHandler(queryAbilityService.GetRegisteredAbilityById(abilityId));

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
            async (a, b, c, d, e, f, g) =>
            {
                await func(a, b, c, d, e, f, g);
                return 1;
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