namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using AbilityService.Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Adds all triggered abilities, and runs all event hooks for the triggered event.
    /// </summary>
    /// <param name="eventProperties">The properties of the event.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing completion.</returns>
    public Task RaiseEvent(EventProperties eventProperties, CancellationToken cancellationToken = default);
}
