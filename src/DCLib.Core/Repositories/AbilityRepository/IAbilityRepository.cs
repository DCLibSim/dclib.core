namespace DCLib.Core.Repositories.AbilityRepository;

using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using Models;

internal interface IAbilityRepository
{
    /// <summary>
    /// Adds an ability to the ability service for it to track.
    /// </summary>
    /// <param name="ability">The ability to add.</param>
    public void AddAbility(Ability ability);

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
    /// Looks through all abilities and returns the ability with the matching id.
    /// </summary>
    /// <param name="abilityId">The unique identifier of the ability to look for.</param>
    /// <returns>
    /// The ability with the matching id.
    /// </returns>
    public Ability? GetAbilityById(AbilityId abilityId);

    /// <summary>
    /// Gets all the continuous abilities.
    /// </summary>
    /// <returns>
    /// All the continuous abilities.
    /// </returns>
    public IEnumerable<Ability> GetContinuousAbilities();

    /// <summary>
    /// Gets all the immediate triggered abilities that are triggered by a specific event.
    /// </summary>
    /// <param name="triggerEvent">The event which will trigger the ability.</param>
    /// <returns>
    /// A collection of immediate abilities that are triggered by an event.
    /// </returns>
    public IEnumerable<Ability> GetImmediateAbilitiesByEvent(TriggerEvent triggerEvent);

    /// <summary>
    /// Gets all the abilities that a player can activate during an open game state.
    /// </summary>
    /// <returns>
    /// A collection of abilities that the player can activate during an open game state.
    /// </returns>
    public IEnumerable<Ability> GetManualAbilities();

    /// <summary>
    /// Gets all the normal triggered abilities that are triggered by a specific event.
    /// </summary>
    /// <param name="triggerEvent">The event which will trigger the ability.</param>
    /// <returns>
    /// A collection of abilities that can be triggered by the event.
    /// </returns>
    public IEnumerable<Ability> GetTriggeredAbilitiesByEvent(TriggerEvent triggerEvent);
    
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
    public IEnumerable<Ability> ResetAbilities(ResetEvent resetEvent);
    
    /// <summary>
    /// Resets the activation counts for a reset event.
    /// </summary>
    /// <param name="resetEvent">The reset event occurring.</param>
    /// <returns>The abilities that got reset.</returns>
    public bool ResetActivationCounts(ResetEvent resetEvent);
}
