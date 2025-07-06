namespace DCLib.Core.Game;

using DCLib.Core.Data.Types;
using DCLib.Core.Extensions;
using DCLib.Core.Game.Delegates;
using DCLib.Core.Game.Models;
using NLua;

internal sealed class Ability
{
    /// <summary>
    /// THe unique identifier of the ability.
    /// </summary>
    public required AbilityId AbilityIdentifier { get; init; }

    /// <summary>
    /// The original source of the ability, used to determine which card is attempting to affect
    /// <see cref="Handler"/>.
    /// </summary>
    public required GameCard Source { get; init; }

    /// <summary>
    /// The card that this ability or effect is being applied to.
    /// </summary>
    public GameCard? Handler { get; internal set; }

    /// <summary>
    /// The player that this ability is registered on.
    /// If you need to get the player the ability belongs to use <see cref="GetHandlerPlayer"/>.
    /// </summary>
    public Player? HandlerPlayer { get; internal set; }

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
    /// Is not necessary for <see cref="AbilityType.Single"/> <see cref="AbilityType.Continuous"/> abilities.
    /// </summary>
    public Location Location { get; internal set; } = Location.AllZones;

    /// <summary>
    /// The trigger condition of the ability, if an event is triggered. This determines
    /// if the effect can be triggered based off the event parameters to prepare it for activation.
    /// </summary>
    public ConditionFunc Condition { get; private set; } = DefaultFunctions.DefaultConditionFunction;

    /// <summary>
    /// The activation condition of the ability, if this condition is not fulfilled the effect will
    /// not consume its count limit.
    /// </summary>
    public ConditionFunc Activation { get; private set; } = DefaultFunctions.DefaultConditionFunction;

    /// <summary>
    /// The effects that get applied when activating the card.
    /// If a <see cref="AbilityType.Continuous"/> has this set, it will never apply.
    /// </summary>
    public OperationFunc? Operation { get; private set; }

    /// <summary>
    /// The effect that gets applied by a continuous ability, if the condition
    /// is fulfilled.
    /// </summary>
    public AppliedEffect Effect { get; private set; } = AppliedEffect.None;

    /// <summary>
    /// Determines whether the effect is active for a continuous ability.
    /// </summary>
    public Func<int>? Value { get; private set; } = () => 1;

    /// <summary>
    /// Separates the trigger events individually from flags into explicit values.
    /// </summary>
    /// <returns>A list of trigger events that this ability's trigger event is comprised of.</returns>
    public IEnumerable<TriggerEvent> GetEventsForAbility()
    {
        var values = Enum.GetValues<TriggerEvent>();
        return values.Where(ev => (Event & ev) > 0);
    }

    /// <summary>
    /// Separates the reset events individually from flags into explicit values.
    /// </summary>
    /// <returns>A list of trigger events that this ability's reset event is comprised of.</returns>
    public IEnumerable<TriggerEvent> GetResetEventsForAbility()
    {
        var values = Enum.GetValues<TriggerEvent>();
        return values.Where(ev => (ResetEvent & ev) > 0);
    }

    /// <summary>
    /// Gets the player that is associated with this ability.
    /// </summary>
    /// <returns>The player that is associated with this ability.</returns>
    public Player GetHandlerPlayer()
    {
        if (Handler is not null)
        {
            return Handler.Controller;
        }

        if (HandlerPlayer is not null)
        {
            return HandlerPlayer.Value;
        }

        throw new InvalidDataException("An ability must be registered to a card or player to be used.");
    }

    /// <summary>
    /// Determines the type of ability, determines whether it's an activated, continuous, triggered, or immediate ability.
    /// </summary>
    /// <param name="abilityType">The type of ability this ability is.</param>
    public void SetType(AbilityType abilityType)
    {
        AbilityType = abilityType;
    }

    /// <summary>
    /// Determines the interactions of the ability based on its ability type.
    /// </summary>
    /// <param name="abilityTypeModifier">A set of ability type modifiers.</param>
    public void SetTypeModifier(AbilityTypeModifier abilityTypeModifier)
    {
        AbilityTypeModifier = abilityTypeModifier;
    }

    // public void SetDescription(string description)
    // {
    //     Description = description;
    // }

    public void SetCondition(ConditionFunc condition)
    {
        Condition = condition;
    }

    public void SetActivate(ConditionFunc condition)
    {
        Activation = condition;
    }

    public void SetOperation(OperationFunc operation)
    {
        Operation = operation;
    }

    internal static void RegisterFunctions(Lua lua)
    {
        lua.RegisterFunction<Ability>(nameof(GetHandlerPlayer));

        lua.RegisterFunction<Ability>(nameof(SetType));
        lua.RegisterFunction<Ability>(nameof(SetTypeModifier));
        // lua.RegisterFunction<Ability>(nameof(SetDescription));
        lua.RegisterFunction<Ability>(nameof(SetCondition));
        lua.RegisterFunction<Ability>(nameof(SetActivate));
        lua.RegisterFunction<Ability>(nameof(SetOperation));
    }
}
