namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Rules.Models;

/// <summary>
/// Per-property Get / Set accessors for abilities held in the repository.
///
/// Design rules:
///   • Every setter accepts an <see cref="AbilityId"/> and resolves whether the ability is
///     currently unregistered or registered before mutating anything.
///   • Setters for properties that are <c>init</c>-only on <see cref="Ability"/> must
///     reconstruct the ability object entirely (see <see cref="ReplaceRegisteredAbility"/>).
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
    /// Replaces a <see cref="RegisteredAbility"/> in whichever typed list currently owns it
    /// with <paramref name="replacement"/>.  Does <em>not</em> touch the reset / event indexes;
    /// callers are responsible for rebuilding those when needed.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    private void ReplaceRegisteredAbility(RegisteredAbility current, RegisteredAbility replacement)
    {
        // Remove from whichever list currently holds it, then add the replacement.
        // We switch on the *replacement* type so the ability ends up in the right list
        // even if AbilityType was also changed before this helper is called.
        switch (current.AbilityType)
        {
            case AbilityType.Continuous:
                continuousAbilities.Remove(current);
                break;
            case AbilityType.Activated:
                activatedAbilities.Remove(current);
                break;
            case AbilityType.Triggered:
                triggeredAbilities.Remove(current);
                break;
            case AbilityType.Immediate:
                immediateAbilities.Remove(current);
                break;
        }

        switch (replacement.AbilityType)
        {
            case AbilityType.Continuous: 
                continuousAbilities.Add(replacement);  
                break;
            case AbilityType.Activated:
                activatedAbilities.Add(replacement);
                break;
            case AbilityType.Triggered:
                triggeredAbilities.Add(replacement);
                break;
            case AbilityType.Immediate:
                immediateAbilities.Add(replacement);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(replacement.AbilityType), "Cannot place a registered ability without a known Ability Type.");
        }
    }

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
            case AbilityType.Activated:
                activatedAbilities.Remove(registered);  
                break;
            case AbilityType.Triggered:
                triggeredAbilities.Remove(registered);  
                break;
            case AbilityType.Immediate:
                immediateAbilities.Remove(registered);  
                break;
        }

        registered.AbilityType = value;

        switch (value)
        {
            case AbilityType.Continuous:
                continuousAbilities.Add(registered);
                break;
            case AbilityType.Activated:
                activatedAbilities.Add(registered);
                break;
            case AbilityType.Triggered:
                triggeredAbilities.Add(registered);   
                break;
            case AbilityType.Immediate:
                immediateAbilities.Add(registered);   
                break;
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
    // -------------------------------------------------------------------------

    public AbilityHandler? GetHandler(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Handler
           ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    /// <remarks>
    /// Because <see cref="RegisteredAbility.Handler"/> is <c>init</c>-only, changing it
    /// requires constructing a new <see cref="RegisteredAbility"/> that copies every
    /// property across with only <c>Handler</c> swapped, then replacing the instance
    /// in whichever typed list owns it.  Unregistered abilities simply update the base
    /// nullable <see cref="Ability.Handler"/> field.
    /// </remarks>
    public void SetHandler(AbilityId abilityId, AbilityHandler value)
    {
        if (unregisteredAbilities.TryGetValue(abilityId, out var unregistered))
        {
            unregistered.Handler = value;
            return;
        }

        var current = GetRegisteredAbilityById(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

        var replacement = new RegisteredAbility(current, value)
        {
            AbilityIdentifier = current.AbilityIdentifier,
            OriginalSource = current.OriginalSource,
            Source = current.Source,
        };
        ReplaceRegisteredAbility(current, replacement);
        RebuildResetIndex(replacement);
    }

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

    public OptionalOverrideFunc? GetOptionalOverride(AbilityId abilityId)
        => ResolveAbility(abilityId)?.OptionalOverride;

    public void SetOperationalOverride(AbilityId abilityId, OptionalOverrideFunc value)
    {
        var ability = ResolveAbility(abilityId);
        ability?.OptionalOverride = value;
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

    public void SetTargetLocation(AbilityId abilityId, Location owner, Location opponent)
    {
        ResolveAbility(abilityId)?.TargetLocation = (owner, opponent);
    }

    // -------------------------------------------------------------------------
    // Source / OriginalSource  (init-only; getters only — see note above)
    // -------------------------------------------------------------------------

    public AbilityHandler GetSource(AbilityId abilityId)
        => ResolveAbility(abilityId)?.Source ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");

    public GameCardId GetOriginalSource(AbilityId abilityId)
        => ResolveAbility(abilityId)?.OriginalSource ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");
    
    /// <summary>
    /// Gets the ability by ID, whether registered or unregistered.
    /// </summary>
    /// <param name="abilityId">The ID of the ability.</param>
    /// <returns>The ability or null if not found.</returns>
    public Ability? GetAbilityById(AbilityId abilityId) => ResolveAbility(abilityId);
}