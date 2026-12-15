namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using DerivedAbilityServices.GrantedRegistration.Models;
using Rules.Models;

/// <summary>
/// Per-property Get / Set accessors for abilities held in the repository.
///
/// Design rules:
///   • Every setter accepts an <see cref="AbilityId"/> and resolves whether the ability is
///     currently unregistered or registered before mutating anything.
///   • Setters for properties that drive repository index structures
///     (<see cref="AbilityType"/>, <see cref="TriggerEvent"/>, <see cref="ResetInformation"/>)
///     tear down the existing index entries and rebuild them after mutation.
///   • Simple mutable properties on a registered ability are mutated in-place; no
///     list reshuffling is required.
/// </summary>
internal partial class AbilityRepository
{
    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Returns the unregistered ability for <paramref name="abilityId"/>, or <c>null</c>.
    /// </summary>
    private Ability? GetUnregisteredAbilityById(AbilityId abilityId)
        => unregisteredAbilities.GetValueOrDefault(abilityId);

    /// <summary>
    /// Resolves an ability regardless of its registration state.
    /// Returns the <see cref="RegisteredAbility"/> when found (preferred), otherwise the raw
    /// <see cref="Ability"/> from the unregistered map, or <c>null</c> if absent.
    /// </summary>
    private Ability? ResolveAbility(AbilityId abilityId) => (Ability?)GetRegisteredAbilityById(abilityId) ?? GetUnregisteredAbilityById(abilityId);
    
    /// <summary>
    /// Rebuilds the reset index entries for <paramref name="ability"/> after a
    /// <see cref="ResetInformation"/> change.  Any existing entries are removed first.
    /// </summary>
    private void RebuildResetIndex(RegisteredAbility ability)
    {
        // Tear down existing entries.
        foreach (var resetEvent in ability.GetResetEventsForAbility())
        {
            abilitiesToReset[resetEvent].Remove(ability.AbilityIdentifier);
        }
        
        abilityResetCountdown.Remove(ability.AbilityIdentifier);

        // Rebuild.
        if (ability.ResetInformation.ResetEvent <= 0)
        {
            return;
        }

        foreach (var resetEvent in ability.GetResetEventsForAbility())
        {
            abilitiesToReset[resetEvent].Add(ability.AbilityIdentifier);
        }

        if (ability.ResetInformation.Countdown > 0)
        {
            abilityResetCountdown[ability.AbilityIdentifier] = ability.ResetInformation.Countdown;
        }
    }

    // -------------------------------------------------------------------------
    // AbilityType  (mutable; moves ability between typed lists when registered)
    // -------------------------------------------------------------------------
    public AbilityType GetAbilityType(AbilityId abilityId)
        => ResolveAbility(abilityId)?.AbilityType
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    /// <remarks>
    /// When the ability is registered this removes it from its current typed list
    /// and inserts it into the list that corresponds to <paramref name="value"/>.
    /// </remarks>
    public void SetAbilityType(AbilityId abilityId, AbilityType value)
    {
        if (unregisteredAbilities.TryGetValue(abilityId, out var unregistered))
        {
            unregistered.AbilityType = value;
            return;
        }

        var registered = GetRegisteredAbilityById(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        // Remove from old list, mutate, add to new list.
        switch (registered.AbilityType)
        {
            case AbilityType.Continuous:
                continuousAbilities.Remove(registered);  
                break;
            case AbilityType.Manual:
                activatedAbilities.Remove(registered);  
                break;
            case AbilityType.Triggered:
                triggeredAbilities.Remove(registered);  
                break;
            case AbilityType.Immediate:
                immediateAbilities.Remove(registered);  
                break;
            case AbilityType.Procedure:
                procedureAbilities.Remove(registered);
                break;
            case AbilityType.Counter:
                counterAbilities.Remove(registered);
                break;
            case AbilityType.Security:
                securityAbilities.Remove(registered);
                break;
            case AbilityType.EventHook:
                eventHooks.Remove(registered);
                break;
            case AbilityType.Unknown:
            default:
                throw new ArgumentOutOfRangeException(nameof(value), "Cannot move a registered ability to an unknown Ability Type.");
        }

        registered.AbilityType = value;

        switch (value)
        {
            case AbilityType.Continuous:
                continuousAbilities.Add(registered);
                break;
            case AbilityType.Manual:
                activatedAbilities.Add(registered);
                break;
            case AbilityType.Triggered:
                triggeredAbilities.Add(registered);   
                break;
            case AbilityType.Immediate:
                immediateAbilities.Add(registered);   
                break;
            case AbilityType.Procedure:
                procedureAbilities.Add(registered);
                break;
            case AbilityType.Counter:
                counterAbilities.Add(registered);
                break;
            case AbilityType.Security:
                securityAbilities.Add(registered);
                break;
            case AbilityType.EventHook:
                eventHooks.Add(registered);
                break;
            case AbilityType.Unknown:
            default:
                throw new ArgumentOutOfRangeException(nameof(value), "Cannot move a registered ability to an unknown Ability Type.");
        }
    }

    // -------------------------------------------------------------------------
    // AbilityTypeModifier  (simple mutable; no index side-effects)
    // -------------------------------------------------------------------------

    public AbilityTypeModifier GetAbilityTypeModifier(AbilityId abilityId)
        => ResolveAbility(abilityId)?.AbilityTypeModifier
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetAbilityTypeModifier(AbilityId abilityId, AbilityTypeModifier value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.AbilityTypeModifier = value;
    }

    // -------------------------------------------------------------------------
    // Applied Effect type (used by continuous abilities only to determine what should change).
    // -------------------------------------------------------------------------
    public AppliedEffect GetEffect(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Effect
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetEffect(AbilityId abilityId, AppliedEffect value)
    {
        var ability = ResolveAbility(abilityId);
        ability?.Effect = value;
    }

    // -------------------------------------------------------------------------
    // ActivationLimit  (simple mutable; no index side-effects)
    // -------------------------------------------------------------------------

    public ActivationCountLimit? GetActivationLimit(AbilityId abilityId) => ResolveAbility(abilityId)?.ActivationLimit;

    public void SetActivationLimit(AbilityId abilityId, ActivationCountLimit? value)
    {
        var ability = ResolveAbility(abilityId) ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.ActivationLimit = value;
    }

    // -------------------------------------------------------------------------
    // CategoryTiming  (simple mutable; no index side-effects)
    // -------------------------------------------------------------------------

    public uint GetCategoryTiming(AbilityId abilityId)
        => ResolveAbility(abilityId)?.CategoryTiming
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetCategoryTiming(AbilityId abilityId, uint value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.CategoryTiming = value;
    }

    // -------------------------------------------------------------------------
    // CategoryKeywordAbility  (simple mutable; no index side-effects)
    // -------------------------------------------------------------------------

    public uint GetCategoryKeywordAbility(AbilityId abilityId)
        => ResolveAbility(abilityId)?.CategoryKeywordAbility
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetCategoryKeywordAbility(AbilityId abilityId, uint value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.CategoryKeywordAbility = value;
    }

    // -------------------------------------------------------------------------
    // CategoryKeywordEffect  (simple mutable; no index side-effects)
    // -------------------------------------------------------------------------

    public uint GetCategoryKeywordEffect(AbilityId abilityId)
        => ResolveAbility(abilityId)?.CategoryKeywordEffect
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetCategoryKeywordEffect(AbilityId abilityId, uint value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.CategoryKeywordEffect = value;
    }

    // -------------------------------------------------------------------------
    // CategoryEffectIcon  (simple mutable; no index side-effects)
    // -------------------------------------------------------------------------

    public uint GetCategoryEffectIcon(AbilityId abilityId)
        => ResolveAbility(abilityId)?.CategoryEffectIcon
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetCategoryEffectIcon(AbilityId abilityId, uint value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.CategoryEffectIcon = value;
    }

    // -------------------------------------------------------------------------
    // Labels  (simple mutable properties; no index side-effects)
    // -------------------------------------------------------------------------

    public int GetLabel(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Label
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetLabel(AbilityId abilityId, int value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.Label = value;
    }

    public LabelObject GetLabelObject(AbilityId abilityId)
        => ResolveAbility(abilityId)?.LabelObject
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetLabelObject(AbilityId abilityId, LabelObject value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.LabelObject = value;
    }

    // -------------------------------------------------------------------------
    // Description  (simple mutable; no index side-effects)
    // -------------------------------------------------------------------------

    public StringIdentifier? GetDescription(AbilityId abilityId) => ResolveAbility(abilityId)?.Description;

    public void SetDescription(AbilityId abilityId, StringIdentifier? value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.Description = value;
    }

    // -------------------------------------------------------------------------
    // Properties  (simple mutable; no index side-effects)
    // -------------------------------------------------------------------------

    public AbilityProperty GetProperties(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Properties
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetProperties(AbilityId abilityId, AbilityProperty value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.Properties = value;
    }

    // -------------------------------------------------------------------------
    // Location  (simple mutable; no index side-effects)
    // -------------------------------------------------------------------------

    public Location GetLocation(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Location
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetLocation(AbilityId abilityId, Location value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.Location = value;
    }

    // -------------------------------------------------------------------------
    // Event  (mutable; drives abilitiesToReset index when registered)
    //
    // Note: TriggerEvent itself does not drive abilitiesToReset — that is driven
    // by ResetInformation. However, if the ability system later adds a
    // triggeredAbilitiesByEvent index this is the correct place to rebuild it.
    // For now the setter is a simple in-place mutation on both states.
    // -------------------------------------------------------------------------

    public TriggerEvent GetEvent(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Event
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetEvent(AbilityId abilityId, TriggerEvent value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.Event = value;
    }

    public Reason GetReasonModifier(AbilityId abilityId)
        => (Reason?)ResolveAbility(abilityId)?.ReasonModifier
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetReasonModifier(AbilityId abilityId, Reason value)
    {
        var ability = ResolveAbility(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        ability.ReasonModifier = (ulong) value;
    }

    // -------------------------------------------------------------------------
    // ResetInformation  (mutable; drives abilitiesToReset + abilityResetCountdown
    //                    when registered — full index rebuild required)
    // -------------------------------------------------------------------------

    public ResetInformation GetResetInformation(AbilityId abilityId)
        => ResolveAbility(abilityId)?.ResetInformation
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    /// <remarks>
    /// When the ability is registered, the existing reset-event index entries and
    /// countdown entry are removed before applying <paramref name="value"/>, then
    /// the index is rebuilt to reflect the new <see cref="ResetInformation"/>.
    /// </remarks>
    public void SetResetInformation(AbilityId abilityId, ResetInformation value)
    {
        if (unregisteredAbilities.TryGetValue(abilityId, out var unregistered))
        {
            unregistered.ResetInformation = value;
            return;
        }

        var registered = GetRegisteredAbilityById(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        registered.ResetInformation = value;
        RebuildResetIndex(registered);
    }

    // -------------------------------------------------------------------------
    // Handler  (init-only on RegisteredAbility; only valid for registered abilities;
    //           requires full object reconstruction)
    // A handler cannot be set, and can only be set at registration time, because it is a core part of the identity of a registered ability.
    // -------------------------------------------------------------------------

    public AbilityHandler? GetHandler(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Handler
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    // -------------------------------------------------------------------------
    // Mutable delegate properties, used by the core rules engine for evaluating game state or changing game state.
    //
    // Condition, Activation, Operation, Value, Target are now settable on Ability.
    // -------------------------------------------------------------------------

    public ConditionFunc GetCondition(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Condition
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetCondition(AbilityId abilityId, ConditionFunc value)
    {
        var ability = ResolveAbility(abilityId);
        ability?.Condition = value;
    }

    public ConditionFunc GetActivation(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Activation
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public void SetActivation(AbilityId abilityId, ConditionFunc value)
    {
        var ability = ResolveAbility(abilityId);
        ability?.Activation = value;
    }

    public OperationFunc? GetOperation(AbilityId abilityId) => ResolveAbility(abilityId)?.Operation;

    public void SetOperation(AbilityId abilityId, OperationFunc? value)
    {
        var ability = ResolveAbility(abilityId);
        ability?.Operation = value;
    }

    public ConditionFunc? GetMandatoryWhen(AbilityId abilityId)
        => ResolveAbility(abilityId)?.MandatoryWhen;

    public void SetMandatoryWhen(AbilityId abilityId, ConditionFunc value)
    {
        var ability = ResolveAbility(abilityId);
        ability?.MandatoryWhen = value;
    }

    public TargetFunc? GetTarget(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Target;

    public void SetTarget(AbilityId abilityId, TargetFunc value)
    {
        var ability = ResolveAbility(abilityId);
        ability?.Target = value;
    }
    

    public ValueFunc? GetValue(AbilityId abilityId) => ResolveAbility(abilityId)?.Value;

    public void SetValue(AbilityId abilityId, ValueFunc? value)
    {
        var ability = ResolveAbility(abilityId);
        ability?.Value = value;
    }
    
    public (Location Owner, Location Opponent)? GetTargetLocation(AbilityId abilityId)
        => ResolveAbility(abilityId)?.TargetLocation;

    public void SetTargetLocation(AbilityId abilityId, Location ownerLocation, Location opponent)
    {
        ResolveAbility(abilityId)?.TargetLocation = (ownerLocation, opponent);
    }

    // -------------------------------------------------------------------------
    // Source / OriginalSource  (init-only; getters only — see note above)
    // -------------------------------------------------------------------------

    public AbilityHandler GetSource(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Source ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public GameCardId GetOriginalSource(AbilityId abilityId)
        => ResolveAbility(abilityId)?.OriginalSource ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");
    
    public AbilitySourceDetails? GetSourceDetails(AbilityId abilityId)
        => GetRegisteredAbilityById(abilityId)?.SourceDetails ?? throw new ArgumentOutOfRangeException($"Could not find registered ability '{abilityId}'.");

    public void SetSourceDetails(AbilityId abilityId, AbilitySourceDetails? sourceRegistrationDetails)
    {
        GetRegisteredAbilityById(abilityId)?.SourceDetails = sourceRegistrationDetails;
    }
    
    public Ability? GetAbilityById(AbilityId abilityId) => ResolveAbility(abilityId);
    
    public IEnumerable<RegisteredAbility> GetAbilitiesRegisteredToOriginalHandler(AbilityHandler handler, AbilityType? type = null)
    {
        if (type is null)
        {
            return
            [
                .. continuousAbilities.Where(AbilityIsHandler),
                .. activatedAbilities.Where(AbilityIsHandler),
                .. triggeredAbilities.Where(AbilityIsHandler),
                .. immediateAbilities.Where(AbilityIsHandler),
                .. securityAbilities.Where(AbilityIsHandler),
                .. counterAbilities.Where(AbilityIsHandler),
                .. procedureAbilities.Where(AbilityIsHandler),
                .. eventHooks.Where(AbilityIsHandler)
            ];
        }

        return type switch
        {
            AbilityType.Unknown => [],
            AbilityType.Continuous => continuousAbilities.Where(AbilityIsHandler),
            AbilityType.Manual => activatedAbilities.Where(AbilityIsHandler),
            AbilityType.Triggered => triggeredAbilities.Where(AbilityIsHandler),
            AbilityType.Immediate => immediateAbilities.Where(AbilityIsHandler),
            AbilityType.Procedure => procedureAbilities.Where(AbilityIsHandler),
            AbilityType.Counter => counterAbilities.Where(AbilityIsHandler),
            AbilityType.Security => securityAbilities.Where(AbilityIsHandler),
            AbilityType.EventHook => securityAbilities.Where(AbilityIsHandler),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unhandled Ability Type.")
        };

        bool AbilityIsHandler(RegisteredAbility ability) => ability.Handler == handler;
    }
}