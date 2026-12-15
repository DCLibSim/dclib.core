namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using BaseQueryServices.Abilities;
using Data.Types;
using DerivedAbilityServices.Activate;
using DerivedAbilityServices.GrantedRegistration;
using Repositories.AbilityRepository;
using Repositories.EffectFlagRepository;
using Repositories.EffectFlagRepository.Models;
using Repositories.GameCharacterRepository;

internal sealed class AbilityService : IAbilityService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IAbilityGrantRegistrationService grantRegistrationService;
    private readonly IQueryAbilityService queryAbilityService;
    private readonly IEffectFlagRepository effectFlagRepository;

    public AbilityService(
        IAbilityRepository abilityRepository,
        IAbilityActivateService abilityActivateService,
        IAbilityGrantRegistrationService grantRegistrationService,
        IGameCharacterRepository gameCharacterRepository,
        IQueryAbilityService queryAbilityService,
        IEffectFlagRepository effectFlagRepository)
    {
        this.abilityRepository = abilityRepository;
        this.abilityActivateService = abilityActivateService;
        this.gameCharacterRepository = gameCharacterRepository;
        this.grantRegistrationService = grantRegistrationService;
        this.queryAbilityService = queryAbilityService;
        this.effectFlagRepository = effectFlagRepository;
    }

    public void SetProperties(AbilityId abilityId, AbilityProperty properties)
    {
        throw new NotImplementedException();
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

    public IReadOnlyList<AbilityId> GetAbilitiesForHandlerWithKeyword(AbilityHandler handler, AbilityKeyword keyword) =>
        queryAbilityService.GetAbilitiesForHandlerWithKeyword(handler, keyword)
            .Select(ability => ability.AbilityIdentifier)
            .ToList();

    public IReadOnlyList<AbilityId> GetAbilitiesForHandlerWithKeywordAction(AbilityHandler handler, EffectKeyword keywordAction) =>
        queryAbilityService.GetAbilitiesForHandlerWithKeywordAction(handler, keywordAction)
            .Select(ability => ability.AbilityIdentifier)
            .ToList();

    public AbilityType GetAbilityType(AbilityId abilityId) => abilityRepository.GetAbilityType(abilityId);

    public ActivationCountLimit? GetActivationLimit(AbilityId abilityId) => abilityRepository.GetActivationLimit(abilityId);

    public StringIdentifier? GetDescription(AbilityId abilityId) => abilityRepository.GetDescription(abilityId);

    public AppliedEffect GetEffect(AbilityId abilityId) => abilityRepository.GetEffect(abilityId);

    public EffectIcon GetEffectIcon(AbilityId abilityId) => (EffectIcon) abilityRepository.GetCategoryEffectIcon(abilityId);

    public TriggerEvent GetEvent(AbilityId abilityId) => abilityRepository.GetEvent(abilityId);

    public int GetLabel(AbilityId abilityId) => abilityRepository.GetLabel(abilityId);

    public Location GetLocation(AbilityId abilityId) => abilityRepository.GetLocation(abilityId);

    public GameCardId GetOriginalSource(AbilityId abilityId) => abilityRepository.GetOriginalSource(abilityId);

    public AbilityProperty GetProperties(AbilityId abilityId) => abilityRepository.GetProperties(abilityId);

    public Reason GetReasonModifier(AbilityId abilityId) => abilityRepository.GetReasonModifier(abilityId);

    public ResetInformation GetResetInformation(AbilityId abilityId) => abilityRepository.GetResetInformation(abilityId);

    public AbilityHandler GetSource(AbilityId abilityId) => abilityRepository.GetSource(abilityId);
    
    public (Location Owner, Location Opponent) GetTargetLocation(AbilityId abilityId)
    {
        var targetRange = abilityRepository.GetTargetLocation(abilityId);
        return (targetRange?.Owner ?? Location.Unknown, targetRange?.Opponent ?? Location.Unknown);
    }

    public void SetActivationLimit(AbilityId abilityId, ActivationCountLimit? activationLimit)
    {
        throw new NotImplementedException();
    }

    public HashSet<Archetype> GetSourceArchetypes(AbilityId abilityId) => grantRegistrationService.GetSourceArchetypes(abilityId);
    
    public CardTypes GetSourceCardTypes(AbilityId abilityId) => grantRegistrationService.GetSourceCardTypes(abilityId);
    
    public Colour GetSourceColour(AbilityId abilityId) => grantRegistrationService.GetSourceColour(abilityId);
    
    public int? GetSourceDp(AbilityId abilityId) => grantRegistrationService.GetSourceDp(abilityId); 
    
    public int? GetSourceLevel(AbilityId abilityId) => grantRegistrationService.GetSourceLevel(abilityId);
    
    public HashSet<int> GetSourceNames(AbilityId abilityId) => grantRegistrationService.GetSourceNames(abilityId);
    
    public HashSet<Trait> GetSourceTraits(AbilityId abilityId) => grantRegistrationService.GetSourceTraits(abilityId);

    public Timing GetTiming(AbilityId abilityId) => (Timing) abilityRepository.GetCategoryTiming(abilityId);

    public void SetTiming(AbilityId abilityId, Timing timing) => abilityRepository.SetCategoryTiming(abilityId, (uint) timing);

    public bool HasTiming(AbilityId abilityId, Timing timing) =>
        queryAbilityService.HasTiming(queryAbilityService.GetAbilityById(abilityId), timing);

    public IReadOnlyList<AbilityId> GetAbilitiesForHandlerWithTiming(AbilityHandler handler, Timing timing) =>
        queryAbilityService.GetAbilitiesForHandlerWithTiming(handler, timing)
            .Select(ability => ability.AbilityIdentifier)
            .ToList();

    public AbilityTypeModifier GetAbilityTypeModifier(AbilityId abilityId) => abilityRepository.GetAbilityTypeModifier(abilityId);
    
    public AbilityHandler? GetHandler(AbilityId abilityId) =>
        queryAbilityService.GetHandler(queryAbilityService.GetRegisteredAbilityById(abilityId));

    public Player GetHandlerPlayer(AbilityId abilityId) =>
        queryAbilityService.GetHandlerPlayer(queryAbilityService.GetRegisteredAbilityById(abilityId));

    public LabelObject GetLabelObject(AbilityId abilityId) => abilityRepository.GetLabelObject(abilityId);

    public TargetFunc? GetTarget(AbilityId abilityId) => abilityRepository.GetTarget(abilityId);

    public void RegisterAbility(AbilityId abilityId, AbilityHandler handler) => grantRegistrationService.RegisterAbility(abilityId, handler);

    public void SetAbilityType(AbilityId abilityId, AbilityType abilityType) => abilityRepository.SetAbilityType(abilityId, abilityType);

    public void SetAbilityTypeModifier(AbilityId abilityId, AbilityTypeModifier abilityTypeModifier) =>
        abilityRepository.SetAbilityTypeModifier(abilityId, abilityTypeModifier);

    public void SetActivation(AbilityId abilityId, ConditionFunc func) => abilityRepository.SetActivation(abilityId, func);

    public void SetCondition(AbilityId abilityId, ConditionFunc func) => abilityRepository.SetCondition(abilityId, func);

    public void SetEffect(AbilityId abilityId, AppliedEffect appliedEffect) => abilityRepository.SetEffect(abilityId, appliedEffect);

    public void SetEvent(AbilityId abilityId, TriggerEvent triggerEvent) => abilityRepository.SetEvent(abilityId, triggerEvent);

    public void SetDescription(AbilityId abilityId, StringIdentifier? description) => abilityRepository.SetDescription(abilityId, description);

    public void SetEffectIcon(AbilityId abilityId, EffectIcon effectIcon) => abilityRepository.SetCategoryEffectIcon(abilityId, (uint) effectIcon);

    public void SetLabel(AbilityId abilityId, int label) => abilityRepository.SetLabel(abilityId, label);

    public void SetLabelObject(AbilityId abilityId, LabelObject labelObject) => abilityRepository.SetLabelObject(abilityId, labelObject);

    public void SetLocation(AbilityId abilityId, Location location) => abilityRepository.SetLocation(abilityId, location);
    
    public void SetMandatoryWhen(AbilityId abilityId, ConditionFunc func) => abilityRepository.SetMandatoryWhen(abilityId, func);

    public void SetOperation(AbilityId abilityId, OperationFunc func) => abilityRepository.SetOperation(abilityId, func);

    public void SetOperation(AbilityId abilityId, OperationAction func) =>
        abilityRepository.SetOperation(abilityId,
            async (a, b, c, d, e, f, g, h) =>
            {
                await func(a, b, c, d, e, f, g, h);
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

    public int GetFlag(AbilityHandler handler, uint group) =>
        effectFlagRepository.GetEffectFlag(new HandlerEffectGroup(handler, group));

    // A countdown of 0 resets the flag the first time the event occurs. The flag repository treats a positive countdown as events to skip first.
    public void RegisterFlag(AbilityHandler handler, uint group, ResetEvent resetEvent = ResetEvent.None) =>
        effectFlagRepository.RegisterEffectFlag(
            new HandlerEffectGroup(handler, group),
            resetEvent == ResetEvent.None ? null : new ResetInformation(resetEvent, 0));
}
