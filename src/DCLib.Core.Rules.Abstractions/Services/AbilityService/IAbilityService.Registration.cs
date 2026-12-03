namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using Abstractions.Models;
using Delegates;
using Models;
using Types;

/// <summary>
/// A public API for manipulating an Ability's game state information.
/// </summary>
public partial interface IAbilityService
{
    /// <summary>
    /// Creates a new unregistered ability from a specified ability handler.
    /// </summary>
    /// <param name="sourceId">The card that is meant to be the source of the ability.</param>
    /// <returns>The ability that was created.</returns>
    public AbilityId CreateAbility(AbilityHandler sourceId);

    /// <summary>
    /// Gets every ability registered to the handler (a card or a character), including the abilities of a character's other cards.
    /// Scripting hosts decide for themselves what to ask of the list (such as whether a card has an ability of a kind).
    /// </summary>
    /// <param name="handler">The handler to get the abilities of.</param>
    /// <returns>The abilities registered to the handler.</returns>
    public IReadOnlyList<AbilityId> GetAbilitiesForHandler(AbilityHandler handler);

    /// <summary>
    /// Gets the ability type modifier of an ability.
    /// </summary>
    /// <param name="abilityId">The ability to retrieve the modifier for.</param>
    /// <returns>The ability type modifier currently set on the ability.</returns>
    public AbilityTypeModifier GetAbilityTypeModifier(AbilityId abilityId);
    
    /// <summary>
    /// Gets the trigger event of an ability.
    /// </summary>
    /// <param name="abilityId">The ability to get the trigger event of.</param>
    /// <returns>The trigger event the ability is set to.</returns>
    public TriggerEvent GetEvent(AbilityId abilityId);

    /// <summary>
    /// Gets the handler for an ability that has been registered.
    /// </summary>
    /// <param name="abilityId">The ability to retrieve the handler for.</param>
    /// <returns>The handler the ability is currently registered to.</returns>
    public AbilityHandler? GetHandler(AbilityId abilityId);

    /// <summary>
    /// Gets the properties of an ability, which mark what kind of ability it is (for example a special rule of the card).
    /// </summary>
    /// <param name="abilityId">The ability to get the properties of.</param>
    /// <returns>The properties of the ability.</returns>
    public AbilityProperty GetProperties(AbilityId abilityId);

    /// <summary>
    /// Gets the target function of an ability.
    /// </summary>
    /// <param name="abilityId">The ability to retrieve the target function for.</param>
    /// <returns>The target function currently set on the ability.</returns>
    public TargetFunc? GetTarget(AbilityId abilityId);

    /// <summary>
    /// Registers an ability to a new handler.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="handler">The new handler of that ability.</param>
    public void RegisterAbility(AbilityId abilityId, AbilityHandler handler);

    /// <summary>
    /// Updates the Ability Type for the specified ability.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="abilityType">The new ability type for that ability.</param>
    public void SetAbilityType(AbilityId abilityId, AbilityType abilityType);

    /// <summary>
    /// Sets the ability type modifier of an ability.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="abilityTypeModifier">The new ability type modifier for that ability.</param>
    public void SetAbilityTypeModifier(AbilityId abilityId, AbilityTypeModifier abilityTypeModifier);

    /// <summary>
    /// Sets the activation condition of an ability. It is checked when the ability is activated directly,
    /// and is separate from the trigger condition set by <see cref="SetCondition"/>.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="func">The function that decides whether the ability may be activated.</param>
    public void SetActivation(AbilityId abilityId, ConditionFunc func);

    /// <summary>
    /// Sets the condition of an ability. For a triggered ability this is the trigger condition,
    /// and for a continuous ability it decides whether the effect applies.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="func">The function that evaluates the condition.</param>
    public void SetCondition(AbilityId abilityId, ConditionFunc func);

    /// <summary>
    /// Sets the applied effect that a continuous ability produces.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="appliedEffect">The applied effect the ability produces.</param>
    public void SetEffect(AbilityId abilityId, AppliedEffect appliedEffect);

    /// <summary>
    /// Sets the event the ability reacts to (for example, the event that triggers a triggered ability).
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="triggerEvent">The event for that ability.</param>
    public void SetEvent(AbilityId abilityId, TriggerEvent triggerEvent);

    /// <summary>
    /// Sets the location the ability's handler must be in for the ability to be active.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="location">The location (or combination of locations, since it is a flags enum) of the handler.</param>
    public void SetLocation(AbilityId abilityId, Location location);

    /// <summary>
    /// Sets the mandatory override function of the ability. So that an optional ability becomes mandatory.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="func">The function that determines whether it becomes mandatory again.</param>
    public void SetMandatoryWhen(AbilityId abilityId, ConditionFunc func);

    /// <summary>
    /// Sets the asynchronous operation of an ability using a function that returns a result.
    /// This is what runs when the ability is activated.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="func">The operation to run on activation.</param>
    public void SetOperation(AbilityId abilityId, OperationFunc func);

    /// <summary>
    /// Sets the operation of an ability using an action that returns nothing.
    /// This is what runs when the ability is activated.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="func">The operation to run on activation.</param>
    public void SetOperation(AbilityId abilityId, OperationAction func);

    /// <summary>
    /// Sets the properties of an ability, which mark what kind of ability it is (for example a special rule of the card).
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="properties">The new properties of that ability.</param>
    public void SetProperties(AbilityId abilityId, AbilityProperty properties);

    /// <summary>
    /// Sets the reason modifier of an ability, which is the reason attached to the effects the ability causes.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="reasonModifier">The reason modifier for that ability.</param>
    public void SetReasonModifier(AbilityId abilityId, Reason reasonModifier);

    /// <summary>
    /// Sets teh reset information of an ability, which is the details on when the ability gets removed from the game.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be reset.</param>
    /// <param name="resetEvent">The time that the ability will be reset.</param>
    /// <param name="countdown">How many times the reset event occurs before it gets reset.</param>
    public void SetResetInformation(AbilityId abilityId, ResetEvent resetEvent, int countdown = 0);

    /// <summary>
    /// Sets the target function of an ability. It is evaluated once per candidate
    /// to decide whether that candidate can be targeted.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="func">The function that decides whether a candidate is a valid target.</param>
    public void SetTarget(AbilityId abilityId, TargetFunc func);

    /// <summary>
    /// Sets the locations in which the ability looks for target candidates, which filters candidates
    /// before the target function is evaluated.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="playerLocation">The locations to search on the handler's player's side.</param>
    /// <param name="opponentLocation">The locations to search on the opponent's side.</param>
    public void SetTargetLocation(AbilityId abilityId, Location playerLocation, Location opponentLocation);

    /// <summary>
    /// Sets the value function of an ability, used to compute a numeric value such as a memory cost
    /// or a modifier amount. It can also be used to pre-check the legality of an action.
    /// </summary>
    /// <param name="abilityId">The ability that needs to be updated.</param>
    /// <param name="func">The function that computes the value.</param>
    public void SetValue(AbilityId abilityId, ValueFunc func);
}