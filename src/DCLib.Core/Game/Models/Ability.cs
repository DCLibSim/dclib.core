namespace DCLib.Core.Game.Models;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Delegates;
using DCLib.Core.Repositories.AbilityRepository.Models;

internal sealed class Ability
{
    /// <summary>
    /// THe unique identifier of the ability.
    /// </summary>
    public required AbilityId AbilityIdentifier { get; init; }

    /// <summary>
    /// The original source of the ability, used to determine which card is attempting to affect <see cref="Handler"/>.
    /// </summary>
    public required AbilityHandler Source { get; init; }

    /// <summary>
    /// The card that this ability or effect is being applied to.
    /// </summary>
    public AbilityHandler Handler { get; internal set; }

    /// <summary>
    /// The ability type which determines how an effect activates.
    /// </summary>
    /// <remarks>
    /// An unknown ability type never activates.
    /// </remarks>
    public AbilityType AbilityType { get; internal set; } = AbilityType.Unknown;

    /// <summary>
    /// The ability type modifier, which determines how the ability type interacts with the game.
    /// </summary>
    /// <remarks>
    /// 
    /// </remarks>
    public AbilityTypeModifier AbilityTypeModifier { get; internal set; } = AbilityTypeModifier.None;

    /// <summary>
    /// 
    /// </summary>
    public AbilityCountLimit? ActivationLimit { get; private set; }

    /// <summary>
    /// A property used purely for categorising the effect for other effects to reference.
    /// It determines the timing the ability is allowed to occur.
    /// </summary>
    public uint CategoryTiming { get; private set; } = (uint) Timing.None;

    /// <summary>
    /// A property used purely for categorising the effect for other effects to reference.
    /// It determines which keyword the ability is. It only tracks the keywords that aren't
    /// called by other abilities. (e.g. Collision, Blocker)
    /// </summary>
    public uint CategoryKeywordAbility { get; private set; } = (uint) AbilityKeyword.None;

    /// <summary>
    /// A property used purely for categorising the effect for other effects to reference.
    /// It determines which keyword(s) the ability calls. It only tracks the keywords that are
    /// called by other abilities. (e.g. Blitz)
    /// </summary>
    public uint CategoryKeywordEffect { get; private set; } = (uint) EffectKeyword.None;

    /// <summary>
    /// A property used purely for categorising the effect for other effects to reference.
    /// It determines which effect icon(s) the ability has attached to it.
    /// </summary>
    public uint CategoryEffectIcon { get; private set; } = (uint) EffectIcon.None;

    /// <summary>
    /// A list of special properties belonging to the card, used for categorisation and determines
    /// how an effect may apply.
    /// </summary>
    public AbilityProperty Properties { get; private set; }

    /// <summary>
    /// The event that causes a <see cref="AbilityType.Triggered"/> or <see cref="AbilityType.Immediate"/> to trigger,
    /// it is not relevant to other ability types.
    /// If a triggered or immediate ability has a no trigger, it will never trigger or activate.
    /// </summary>
    public TriggerEvent Event { get; internal set; } = TriggerEvent.None;

    /// <summary>
    /// The event that causes the ability to be removed from its <see cref="Handler"/>, and no longer apply.
    /// Should only be used for 
    /// </summary>
    public TriggerEvent ResetEvent { get; internal set; } = TriggerEvent.None;

    /// <summary>
    /// The locations this ability can be applied.
    /// </summary>
    public Location Location { get; internal set; } = Location.AllZones;

    /// <summary>
    /// The trigger condition of the ability, if an event is triggered. This determines
    /// if the effect can be triggered based off the event parameters to prepare it for activation.
    /// </summary>
    public ConditionFunc Condition { get; init; } = DefaultFunctions.DefaultConditionFunction;

    /// <summary>
    /// The activation condition of the ability, if this condition is not fulfilled the effect will
    /// not consume its count limit.
    /// </summary>
    public ConditionFunc Activation { get; init; } = DefaultFunctions.DefaultConditionFunction;

    /// <summary>
    /// The effects that get applied when activating the card.
    /// If a <see cref="AbilityType.Continuous"/> has this set, it will never apply.
    /// </summary>
    public OperationFunc? Operation { get; init; }

    /// <summary>
    /// The effect that gets applied by a continuous ability, if the condition
    /// is fulfilled.
    /// </summary>
    public AppliedEffect Effect { get; init; } = AppliedEffect.None;

    /// <summary>
    /// Determines whether the effect is active for a continuous ability.
    /// </summary>
    public Func<int>? Value { get; init; } = () => 1;

    /// <summary>
    /// Separates the trigger events individually from flags into explicit values.
    /// </summary>
    /// <returns>A list of trigger events that this ability's trigger event comprises.</returns>
    public IEnumerable<TriggerEvent> GetEventsForAbility()
    {
        var values = Enum.GetValues<TriggerEvent>();
        return values.Where(ev => (Event & ev) > 0);
    }

    /// <summary>
    /// Separates the reset events individually from flags into explicit values.
    /// </summary>
    /// <returns>A list of trigger events that this ability's reset event comprises.</returns>
    public IEnumerable<TriggerEvent> GetResetEventsForAbility()
    {
        var values = Enum.GetValues<TriggerEvent>();
        return values.Where(ev => (ResetEvent & ev) > 0);
    }
}

/// <summary>
/// At what point the ability's count will reset.
/// </summary>
public enum AbilityCountResetType
{
    /// <summary>
    /// Resets when the turn ends by default.
    /// </summary>
    Turn = 0,
    /// <summary>
    /// The ability count does not reset.
    /// </summary>
    Game = 1,
}

/// <summary>
/// The activation limit for the ability.
/// </summary>
/// <param name="Count">How many times the ability can be activated before reaching its limit.</param>
/// <param name="ResetType">When the activation limit resets, by default it is <see cref="AbilityCountResetType.Turn"/>.</param>
/// <param name="GlobalFlagGroup">The global flag group key that it applies to. If it is not specified, it is implied to be the handler.</param>
public sealed record AbilityCountLimit(uint Count, AbilityCountResetType ResetType, GlobalEffectGroup? GlobalFlagGroup = null);

/// <summary>
/// A global group to assign a flag or count limit to, used as a key. 
/// </summary>
/// <param name="SetId">The card's unique identifier to attach it to.</param>
/// <param name="Group">Which group of the <paramref name="SetId"/> to track against.</param>
public sealed record GlobalEffectGroup(string SetId, uint Group);