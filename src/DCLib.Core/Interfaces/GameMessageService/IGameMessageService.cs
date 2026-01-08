namespace DCLib.Core.Interfaces.GameMessageService;

using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Interfaces.GameMessageService.Types;

/// <summary>
/// A service for sending messages to the game client.
/// </summary>
/// <remarks>
/// This should not be defined by the class library and should be defined by the game client or server instead.
/// </remarks>
public interface IGameMessageService
{
    /// <summary>
    /// Asks the player to choose an ability from a list of abilities.
    /// </summary>
    /// <param name="player">The player that needs to make the choice.</param>
    /// <param name="abilities">The abilities that the player can choose from.</param>
    /// <param name="cancellationToken">A cancellation token to observe for cancellation requests.</param>
    /// <returns>The player's chosen ability.</returns>
    public Task<AbilityId> ChooseAbility(Player player, IEnumerable<AbilityId> abilities, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the player to choose an action from an open game state.
    /// </summary>
    /// <param name="player">The player that needs to make the choice.</param>
    /// <param name="gameStateActions">A set actions the player can choose to make.</param>
    /// <param name="cancellationToken">A cancellation token to observe for cancellation requests.</param>
    /// <returns>The player's chosen game state action.</returns>
    public Task<IGameStateAction> ChooseOpenGameStateAction(Player player, IEnumerable<IGameStateAction> gameStateActions, CancellationToken cancellationToken = default);
}
