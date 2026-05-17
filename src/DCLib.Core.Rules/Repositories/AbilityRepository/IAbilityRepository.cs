namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Types;
using Models;
using Rules.Models;
using Abstractions.Services.AbilityService.Models;

internal interface IAbilityRepository
{
    /// <summary>
    /// Gets the activation count for the global group.
    /// </summary>
    /// <param name="group">The global group.</param>
    /// <returns>The number of times that global group has activated without resetting.</returns>
    public int CheckGlobalActivationCount(GlobalEffectGroup group);

    /// <summary>
    /// Gets the activation count for the handler group.
    /// </summary>
    /// <param name="group">The handler group.</param>
    /// <returns>The number of times that handler group has activated without resetting.</returns>
    public int CheckHandlerActivationCount(HandlerEffectGroup group);

    /// <summary>
    /// Creates a new unregistered ability with the specified source and original source.
    /// The ability will have no handler and must be registered later.
    /// </summary>
    /// <param name="source">The source of the ability.</param>
    /// <param name="originalSource">The original source card that initiated the ability chain.</param>
    /// <returns>The ID of the newly created unregistered ability.</returns>
    public AbilityId CreateAbility(AbilityHandler source, GameCardId originalSource);

    /// <summary>
    /// Creates a new unregistered ability with the specified source.
    /// The source is used for both the source and original source.
    /// The ability will have no handler and must be registered later.
    /// </summary>
    /// <param name="source">The source card of the ability.</param>
    /// <returns>The ID of the newly created unregistered ability.</returns>
    public AbilityId CreateAbility(GameCardId source);

    /// <summary>
    /// Creates a clone of an existing ability with a new unique identifier.
    /// The clone will have the same properties but a different AbilityId.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to clone.</param>
    /// <returns>The ID of the newly cloned ability.</returns>
    public AbilityId CloneAbility(AbilityId abilityId);

    /// <summary>
    /// Registers an existing ability with a handler, creating a RegisteredAbility.
    /// This method is used to assign a handler to an unregistered ability.
    /// </summary>
    /// <param name="abilityId">The ID of the ability to register.</param>
    /// <param name="handler">The handler to assign to the ability.</param>
    /// <returns>The ID of the registered ability (same as input).</returns>
    public AbilityId RegisterAbility(AbilityId abilityId, AbilityHandler handler);

    /// <summary>
    /// Looks through all registered abilities and returns the ability with the matching id.
    /// Does not grab any abilities that have not been registered yet.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability to look for.</param>
    /// <returns>
    /// The ability with the matching id.
    /// </returns>
    public RegisteredAbility? GetRegisteredAbilityById(AbilityId abilityId);

    /// <summary>
    /// Gets all the continuous abilities.
    /// </summary>
    /// <returns>
    /// All the continuous abilities.
    /// </returns>
    public IEnumerable<RegisteredAbility> GetContinuousAbilities();

    /// <summary>
    /// Gets all the immediate triggered abilities that are triggered by a specific event.
    /// </summary>
    /// <param name="triggerEvent">The event which will trigger the ability.</param>
    /// <returns>
    /// A collection of immediate abilities that are triggered by an event.
    /// </returns>
    public IEnumerable<RegisteredAbility> GetImmediateAbilitiesByEvent(TriggerEvent triggerEvent);

    /// <summary>
    /// Gets all the abilities that a player can activate during an open game state.
    /// </summary>
    /// <returns>
    /// A collection of abilities that the player can activate during an open game state.
    /// </returns>
    public IEnumerable<RegisteredAbility> GetManualAbilities();

    /// <summary>
    /// Gets all the normal triggered abilities that are triggered by a specific event.
    /// </summary>
    /// <param name="triggerEvent">The event which will trigger the ability.</param>
    /// <returns>
    /// A collection of abilities that can be triggered by the event.
    /// </returns>
    public IEnumerable<RegisteredAbility> GetTriggeredAbilitiesByEvent(TriggerEvent triggerEvent);
    
    /// <summary>
    /// Increments the activation count for a global group.
    /// </summary>
    /// <param name="group">The global effect group.</param>
    /// <param name="resetInformation">The event on which to reset the count.</param>
    /// <returns>If the activation count was incremented.</returns>
    public bool RegisterGlobalActivationCount(GlobalEffectGroup group, ResetInformation? resetInformation = null);
    
    /// <summary>
    /// Increments the activation count for a handler group.
    /// </summary>
    /// <param name="group">The handler group.</param>
    /// <param name="resetInformation">The event on which to reset the count.</param>
    /// <returns>If activation count was incremented.</returns>
    public bool RegisterHandlerActivationCount(HandlerEffectGroup group, ResetInformation? resetInformation = null);

    /// <summary>
    /// Removes an ability from the ability repository.
    /// </summary>
    /// <param name="ability">The unique identifier of the ability.</param>
    /// <returns>If an ability was found and removed.</returns>
    public bool RemoveAbility(AbilityId ability);
    
    /// <summary>
    /// Resets all abilities for a reset event.
    /// </summary>
    /// <param name="resetEvent">The reset event occurring.</param>
    /// <returns>The abilities that got reset.</returns>
    public IEnumerable<RegisteredAbility> ResetAbilities(ResetEvent resetEvent);
    
    /// <summary>
    /// Resets the activation counts for a reset event.
    /// </summary>
    /// <param name="resetEvent">The reset event occurring.</param>
    /// <returns>The abilities that got reset.</returns>
    public bool ResetActivationCounts(ResetEvent resetEvent);

    /// <summary>
    /// Sets the condition function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The condition function to set.</param>
    public void SetCondition(AbilityId abilityId, Abstractions.Delegates.ConditionFunc value);

    /// <summary>
    /// Sets the activation function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The activation function to set.</param>
    public void SetActivation(AbilityId abilityId, Abstractions.Delegates.ConditionFunc value);

    /// <summary>
    /// Sets the operation function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The operation function to set.</param>
    public void SetOperation(AbilityId abilityId, Abstractions.Delegates.OperationFunc? value);

    /// <summary>
    /// Sets the applied effect for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The applied effect to set.</param>
    public void SetEffect(AbilityId abilityId, AppliedEffect value);

    /// <summary>
    /// Sets the value function for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The value function to set.</param>
    public void SetValue(AbilityId abilityId, Func<int>? value);

    /// <summary>
    /// Sets the ability type for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The ability type to set.</param>
    public void SetAbilityType(AbilityId abilityId, AbilityType value);

    /// <summary>
    /// Sets the trigger event for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The trigger event to set.</param>
    public void SetEvent(AbilityId abilityId, TriggerEvent value);

    /// <summary>
    /// Sets the description for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="value">The description to set.</param>
    public void SetDescription(AbilityId abilityId, StringIdentifier? value);

    /// <summary>
    /// Sets the active location for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="location">The location in which the ability is active.</param>
    public void SetLocation(AbilityId abilityId, Location location);

    /// <summary>
    /// Sets the active target condition for the specified ability.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability.</param>
    /// <param name="target">The new target func to evaluate when evaluating the continuous operation.</param>
    public void SetTarget(AbilityId abilityId, ContinuousTargetFunc target);
}
