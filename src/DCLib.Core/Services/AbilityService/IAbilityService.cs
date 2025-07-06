namespace DCLib.Core.Services.AbilityService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Services.AbilityService.Models;

internal interface IAbilityService
{
    /// <summary>
    /// Adds an ability to the ability service for it to track.
    /// </summary>
    /// <param name="ability">The ability to add.</param>
    public void AddAbility(Ability ability);

    /// <summary>
    /// Pops out all of the abilities that got triggered before the trigger window.
    /// </summary>
    /// <returns>A list of abilities that have been triggered before its window.</returns>
    public IEnumerable<Ability> PopTriggeredAbilities();

    /// <summary>
    /// Finds all the triggered abilities that trigger from an event and its event parameters.
    /// </summary>
    /// <param name="triggerEvent">The event that occurred and used to find the events that triggered.</param>
    /// <param name="eventProperties">A set of event properties to be used as parameters inside the trigger conditions.</param>
    public void TriggerAbilitiesByEvent(TriggerEvent triggerEvent, EventProperties eventProperties);
}
