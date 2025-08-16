namespace DCLib.Core.Services.InstanceService;

using Game;
using Game.Models;

/// <summary>
/// Provides methods for retrieving game instances by their identifier or associated card.
/// Used to access game instance data for querying and game logic.
/// </summary>
internal interface IGetInstanceService
{
    /// <summary>
    /// Retrieves the game instance with the specified identifier.
    /// Returns the instance if found, or null otherwise.
    /// </summary>
    /// <param name="instanceId">The identifier of the game instance.</param>
    /// <returns>The <see cref="GameInstance"/> if found; otherwise, null.</returns>
    public GameInstance? GetInstance(GameInstanceId instanceId);

    /// <summary>
    /// Finds the game instance that contains the specified card.
    /// Returns the instance if found, or null otherwise.
    /// </summary>
    /// <param name="cardId">The identifier of the card to search for.</param>
    /// <returns>The <see cref="GameInstance"/> containing the card, or null.</returns>
    public GameInstance? FindByCard(GameCardId cardId);
}