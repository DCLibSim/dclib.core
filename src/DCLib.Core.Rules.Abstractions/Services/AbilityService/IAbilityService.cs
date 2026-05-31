namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using Abstractions.Models;
using Types;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;

/// <summary>
/// A service used for performing publicly available actions to an ability.
/// </summary>
public interface IAbilityService
{
    /// <summary>
    /// Creates a new ability with the specified source and handler.
    /// </summary>
    /// <param name="source">The source card of the ability.</param>
    /// <param name="handler">The handler for the ability.</param>
    /// <returns>The unique identifier of the created ability.</returns>
    public AbilityId CreateAbility(GameCardId source, AbilityHandler handler);

    /// <summary>
    /// Creates a new ability with the specified source, handler, and original source.
    /// </summary>
    /// <param name="source">The source handler of the ability.</param>
    /// <param name="handler">The handler for the ability.</param>
    /// <param name="originalSource">The original source card that initiated the chain.</param>
    /// <returns>The unique identifier of the created ability.</returns>
    public AbilityId CreateAbility(AbilityHandler source, AbilityHandler handler, GameCardId originalSource);

    /// <summary>
    /// Creates a new ability with the specified source.
    /// The ability will have no handler and must be registered later.
    /// </summary>
    /// <param name="source">The source card of the ability.</param>
    /// <returns>The unique identifier of the created ability.</returns>
    public AbilityId CreateAbility(GameCardId source);

    /// <summary>
    /// Activates the specified ability and performs all operations.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability to activate.</param>
    /// <returns>True if the ability was successfully activated, false otherwise.</returns>
    public bool ActivateAbility(AbilityId abilityId);

    /// <summary>
    /// Retrieves the description string for the specified ability for display purposes.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The string identifier for the ability's description, or null if not found.</returns>
    public StringIdentifier? GetAbilityDescription(AbilityId abilityId);

    /// <summary>
    /// Gets the ability type modifier for the specified ability (used to determine if an ability is treated as a rule or effect).
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The ability type modifier.</returns>
    public AbilityTypeModifier GetAbilityTypeModifier(AbilityId abilityId);

    /// <summary>
    /// Gets the identifier of the ability currently being activated, if any.
    /// </summary>
    /// <returns>The ability ID currently activating, or null if none.</returns>
    public AbilityId? GetCurrentActivatingAbility();

    /// <summary>
    /// Retrieves the card that is handling the specified ability's effects.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The game card ID of the handler, or null if not applicable.</returns>
    public GameCardId? GetHandlerCard(AbilityId abilityId);

    /// <summary>
    /// Retrieves the player who is handling the specified ability's effects.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The player handling the ability.</returns>
    public Player GetHandlerPlayer(AbilityId abilityId);
    
    /// <summary>
    /// Retrieves the operation of the ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The operation function that will run when the ability is executed.</returns>
    public OperationFunc? GetOperation(AbilityId abilityId);

    /// <summary>
    /// Retrieves the original source card that initiated the chain of abilities.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The game card ID of the original source, or null if not found.</returns>
    public GameCardId? GetOriginalSourceCard(AbilityId abilityId);

    /// <summary>
    /// Retrieves the source card that directly triggered the ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The game card ID of the source, or null if not found.</returns>
    public GameCardId? GetSourceCard(AbilityId abilityId);
    
    /// <summary>
    /// Gets the target function for a continuous ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns>The targeting function for a continuous ability.</returns>
    public TargetFunc GetTarget(AbilityId abilityId);

    /// <summary>
    /// Gets the ability's value function, used for continuous abilities that need to return a value to check against game state.
    /// Also used for triggered abilities that specifically reduce memory cost, for checking card legality.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <returns></returns>
    public ValueFunc? GetValue(AbilityId abilityId);

    /// <summary>
    /// Registers an existing ability with a handler.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="handler">The handler for the ability.</param>
    /// <returns>The unique identifier of the registered ability.</returns>
    public AbilityId RegisterAbility(AbilityId abilityId, AbilityHandler handler);

    /// <summary>
    /// Sets the condition function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="condition">The condition function to set.</param>
    public void SetCondition(AbilityId abilityId, ConditionFunc condition);

    /// <summary>
    /// Sets the activation function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="activation">The activation function to set.</param>
    public void SetActivation(AbilityId abilityId, ConditionFunc activation);

    /// <summary>
    /// Sets the applied effect for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="effect">The applied effect to set.</param>
    public void SetEffect(AbilityId abilityId, AppliedEffect effect);
    
    /// <summary>
    /// Sets the operation function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="operation">The operation function to change it to, that doesn't return an integer.</param>
    public void SetOperation(AbilityId abilityId, OperationAction? operation);

    /// <summary>
    /// Sets the operation function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="operation">The operation function to set that returns an integer.</param>
    public void SetOperation(AbilityId abilityId, OperationFunc? operation);

    /// <summary>
    /// Sets the ability type for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="abilityType">The ability type to set.</param>
    public void SetAbilityType(AbilityId abilityId, AbilityType abilityType);

    /// <summary>
    /// Sets the ability type modifier for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="modifier">The ability type modifier to set.</param>
    public void SetAbilityTypeModifier(AbilityId abilityId, AbilityTypeModifier modifier);

    /// <summary>
    /// Sets the trigger event for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="triggerEvent">The trigger event to set.</param>
    public void SetEvent(AbilityId abilityId, TriggerEvent triggerEvent);

    /// <summary>
    /// Sets the description for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="description">The description to set.</param>
    public void SetDescription(AbilityId abilityId, StringIdentifier? description);
    
    /// <summary>
    /// Sets the location value for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="location">The location in which this ability is active.</param>
    public void SetLocation(AbilityId abilityId, Location location);

    /// <summary>
    /// Sets the target condition for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="target">The condition to evaluate when checking a continuous effect.</param>
    public void SetTarget(AbilityId abilityId, TargetFunc target);

    /// <summary>
    /// Sets the value function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The value function to set.</param>
    public void SetValue(AbilityId abilityId, ValueFunc? value);
}