namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using AbilityService.Models;
using Abstractions.Types;
using Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Activates a registered ability directly, as an effect does when it makes another ability happen (an Option's Use Procedure activating
    /// the Option's Main effect).
    /// </summary>
    /// <remarks>
    /// The ability is activated for its handler's player, with no trigger event, so it receives no target cards, characters or player.
    /// It does not need a trigger event, and the same checks as any activation apply: its handler must be in the ability's location, it must
    /// satisfy its count limit and condition, and nothing may prevent it from activating. An optional ability still asks its player whether to activate.
    /// </remarks>
    /// <param name="abilityId">The registered ability to activate.</param>
    /// <param name="eventProperties">The event properties the ability is activating under.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>A task representing whether the ability was activated. It is false if it could not be, or its player declined.</returns>
    public Task<bool> ActivateAbility(AbilityId abilityId, EventProperties eventProperties, CancellationToken cancellationToken = default);
}
