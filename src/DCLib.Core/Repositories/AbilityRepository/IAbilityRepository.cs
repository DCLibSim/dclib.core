namespace DCLib.Core.Repositories.AbilityRepository;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using Game.Models;
using Models;

internal interface IAbilityRepository
{
    /// <summary>
    /// Adds an ability to the ability service for it to track.
    /// </summary>
    /// <param name="ability">The ability to add.</param>
    public void AddAbility(Ability ability);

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
    /// <param name="eventProperties">The properties of the event to check the ability condition.</param>
    /// <returns>
    /// A collection of immediate abilities that are triggered by an event.
    /// </returns>
    public IEnumerable<Ability> GetImmediateAbilitiesByEvent(TriggerEvent triggerEvent, EventProperties eventProperties);

    /// <summary>
    /// Gets all the abilities that a player can activate during an open game state.
    /// </summary>
    /// <returns>
    /// A collection of active abilities that the player can activate during an open game state.
    /// </returns>
    public IEnumerable<Ability> GetManualAbilities();

    /// <summary>
    /// Gets all the normal triggered abilities that are triggered by a specific event.
    /// </summary>
    /// <param name="triggerEvent">The event which will trigger the ability.</param>
    /// <param name="eventProperties">The properties of the event to check the ability condition.</param>
    /// <returns>
    /// A collection of abilities that can be triggered by the event.
    /// </returns>
    public IEnumerable<Ability> GetTriggeredAbilitiesByEvent(TriggerEvent triggerEvent, EventProperties eventProperties);

    /// <summary>
    /// Removes an ability from the ability repository.
    /// </summary>
    /// <param name="ability">The unique identifier of the ability.</param>
    /// <returns>If an ability was found and removed.</returns>
    public bool RemoveAbility(AbilityId ability);
}
