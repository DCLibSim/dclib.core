namespace DCLib.Core.Rules.Abstractions.Models;

using Delegates;
using Services.AbilityService.Models;
using Types;

/// <summary>
/// Represents an ability that can be applied to game cards, defining how effects are triggered, activated, and managed within the game rules.
/// Abilities encapsulate the logic for continuous effects, triggered responses, and immediate actions based on game events.
/// </summary>
public class Ability
{
    /// <summary>
    /// THe unique identifier of the ability.
    /// </summary>
    public required AbilityId AbilityIdentifier { get; init; }

    /// <summary>
    /// The original card whose text has caused this chain of abilities, if an ability is creating another
    /// ability its original source should the previous ability's <see cref="OriginalSource"/>.
    /// </summary>
    public required GameCardId OriginalSource { get; init; }

    /// <summary>
    /// The source of the ability, used to determine which card is attempting to affect <see cref="Handler"/>.
    /// If the source of the ability was a <see cref="GameCharacter"/>, the source should be the top card of the character.
    /// </summary>
    public required AbilityHandler Source { get; init; }

    /// <summary>
    /// The card that this ability or effect is being applied to.
    /// This is null for unregistered abilities that haven't been assigned to a handler yet.
    /// </summary>
    /// <remarks>
    /// Should only be set once on Registration.
    /// </remarks>
    public virtual AbilityHandler? Handler { get; init; }

    /// <summary>
    /// The ability type which determines how an effect activates.
    /// </summary>
    /// <remarks>
    /// An unknown ability type never activates.
    /// </remarks>
    public AbilityType AbilityType { get; set; } = AbilityType.Unknown;

    /// <summary>
    /// The ability type modifier, which determines how the ability type interacts with the game.
    /// </summary>
    /// <remarks>
    /// 
    /// </remarks>
    public AbilityTypeModifier AbilityTypeModifier { get; set; } = AbilityTypeModifier.None;

    /// <summary>
    /// Limits how many times this ability can be activated per turn or game phase, preventing overuse.
    /// </summary>
    public ActivationCountLimit? ActivationLimit { get; set; }

    /// <summary>
    /// A property used purely for categorising the effect for other effects to reference.
    /// It determines the timing the ability is allowed to occur.
    /// </summary>
    public uint CategoryTiming { get; set; } = (uint) Timing.None;

    /// <summary>
    /// A property used purely for categorising the effect for other effects to reference.
    /// It determines which keyword the ability is. It only tracks the keywords that aren't
    /// called by other abilities. (e.g. Collision, Blocker)
    /// </summary>
    public uint CategoryKeywordAbility { get; set; } = (uint) AbilityKeyword.None;

    /// <summary>
    /// A property used purely for categorising the effect for other effects to reference.
    /// It determines which keyword(s) the ability calls. It only tracks the keywords that are
    /// called by other abilities. (e.g. Blitz)
    /// </summary>
    public uint CategoryKeywordEffect { get; set; } = (uint) EffectKeyword.None;

    /// <summary>
    /// A property used purely for categorising the effect for other effects to reference.
    /// It determines which effect icon(s) the ability has attached to it.
    /// </summary>
    public uint CategoryEffectIcon { get; set; } = (uint) EffectIcon.None;

    /// <summary>
    /// A property used for defining what string identifier to use for describing the ability
    /// in an ability selection screen.
    /// </summary>
    public StringIdentifier? Description { get; set; }

    /// <summary>
    /// A list of special properties belonging to the card, used for categorisation and determines
    /// how an effect may apply.
    /// </summary>
    public AbilityProperty Properties { get; set; }

    /// <summary>
    /// The event that causes a <see cref="AbilityType.Triggered"/> or <see cref="AbilityType.Immediate"/> to trigger,
    /// it is not relevant to other ability types.
    /// If a triggered or immediate ability has a no trigger, it will never trigger or activate.
    /// </summary>
    public TriggerEvent Event { get; set; } = TriggerEvent.None;
    
    /// <summary>
    /// The effect that gets applied by a continuous ability, if the condition
    /// is fulfilled.
    /// </summary>
    public AppliedEffect Effect { get; set; } = AppliedEffect.None;

    /// <summary>
    /// The event that causes the ability to be removed from its <see cref="Handler"/>, and no longer apply.
    /// Used to manage ability duration and cleanup in game state.
    /// </summary>
    public ResetInformation ResetInformation { get; set; } = new(ResetEvent.None, 0);

    /// <summary>
    /// The locations this ability can be applied.
    /// </summary>
    public Location Location { get; set; } = Location.AllZones;

    /// <summary>
    /// The trigger condition of the ability, if an event is triggered. This determines
    /// if the effect can be triggered based off the event parameters to prepare it for activation.
    /// </summary>
    public ConditionFunc? Condition { get; set; } = null;

    /// <summary>
    /// The activation condition of the ability, if this condition is not fulfilled the effect will
    /// not consume its count limit.
    /// </summary>
    public ConditionFunc Activation { get; set; } = DefaultFunctions.DefaultConditionFunction;

    /// <summary>
    /// The effects that get applied asynchronously when activating the card.
    /// If a <see cref="AbilityType.Continuous"/> has this set, it will only apply depending on the <see cref="AppliedEffect"/> type.
    /// The return value does not matter unless it's <see cref="AbilityType.Continuous"/>.
    /// </summary>
    public OperationFunc? Operation { get; set; }
    
    /// <summary>
    /// Overrides the optional setting of an ability making it mandatory, if it evaluates to true.
    /// </summary>
    /// <remarks>
    /// Used in particular by effects that reduce memory cost, because if they were required for evaluating a legality pre-checks it is no longer optional.
    /// Also, used for abilities that don't become mandatory until a specific condition is met (e.g. BT27 Dantemon, and BT26 Bacchusmon).
    /// Re-use ConditionFunc, as it should be able to check against the event being performed. 
    /// </remarks>
    public ConditionFunc? MandatoryWhen { get; set; }

    /// <summary>
    /// Used by continuous abilities to check if applies to a specific card, character, player, or ability.
    /// </summary>
    public TargetFunc? Target { get; set; }

    /// <summary>
    /// Used by continuous abilities to filter down which locations to get cards or characters from.
    /// </summary>
    public (Location Owner, Location Opponent) TargetLocation { get; set; } = (Location.AllZones, Location.AllZones);

    /// <summary>
    /// Determines whether the effect is active for a continuous ability.
    /// </summary>
    /// <remarks>
    /// Used by applied effects to provide a dynamic value based on what is changing.
    /// Also used by triggered abilities that specifically reduce memory cost, so that it can be used for pre-checking legality of an action.
    /// </remarks>
    public ValueFunc? Value { get; set; }

    /// <summary>
    /// A reason modifier that is passed to a rules operation, when a <see cref="AbilityType.Continuous"/> <see cref="AppliedEffect"/> has changed the rules for it.
    /// </summary>
    public ulong ReasonModifier { get; set; } = (ulong) Reason.None;

    /// <summary>
    /// A label used to keep track of a value related to the ability.
    /// </summary>
    public int Label { get; set; }

    /// <summary>
    /// A label used to keep track of another object related to the ability (possibly, a card, a character, or another ability).
    /// </summary>
    public Guid LabelObject { get; set; }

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
    /// <returns>A list of reset events that this ability's reset event comprises.</returns>
    public IEnumerable<ResetEvent> GetResetEventsForAbility()
    {
        var values = Enum.GetValues<ResetEvent>();
        return values.Where(ev => (this.ResetInformation.ResetEvent & ev) > 0);
    }
}