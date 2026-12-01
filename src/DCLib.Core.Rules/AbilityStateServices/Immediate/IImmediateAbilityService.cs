namespace DCLib.Core.Rules.AbilityStateServices.Immediate;

using Abstractions.Services.AbilityService.Models;
using Models;

/// <summary>
/// A service for getting immediate abilities that are triggered by an event.
/// </summary>
internal interface IImmediateAbilityService
{
    /// <summary>
    /// Gets the immediate abilities that are triggered by an event, and can be activated.
    /// </summary>
    /// <param name="eventProperties">The event details to trigger abilities from.</param>
    /// <returns>A list of immediate abilities that can be activated.</returns>
    public IEnumerable<RegisteredAbility> GetTriggeredImmediateAbilities(EventProperties eventProperties);
}