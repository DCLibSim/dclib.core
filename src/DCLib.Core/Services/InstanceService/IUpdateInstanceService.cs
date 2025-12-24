namespace DCLib.Core.Services.InstanceService;

using Data.Types;
using Game;
using Game.Models;

/// <summary>
/// Provides methods for creating and deleting game instances, as well as retrieving them.
/// Used to manage the lifecycle of game instances within a game field.
/// </summary>
internal interface IUpdateInstanceService : IGetInstanceService
{
    /// <summary>
    /// Creates a new game instance for the specified player at the given location and field, using the provided game card.
    /// Returns the created instance or null if creation is not possible.
    /// </summary>
    /// <param name="targetPlayer">The player who will control the instance.</param>
    /// <param name="location">The location where the instance will be placed.</param>
    /// <param name="gameCard">The card to be used for the instance.</param>
    /// <param name="targetField">The field where the instance will be created.</param>
    /// <returns>The created <see cref="GameInstance"/> or null.</returns>
    public GameInstance? CreateInstance(Player targetPlayer, Location location, GameCard gameCard, GameField targetField);

    /// <summary>
    /// Deletes the game instance with the specified identifier.
    /// Returns true if the instance was successfully deleted, false otherwise.
    /// </summary>
    /// <param name="instanceId">The identifier of the instance to delete.</param>
    /// <param name="moveTo">The location to move the top card to.</param>
    /// <returns>True if the instance was deleted; otherwise, false.</returns>
    public bool DeleteInstance(GameInstanceId instanceId, Location moveTo);
}