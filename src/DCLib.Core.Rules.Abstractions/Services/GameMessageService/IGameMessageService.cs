namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService;

using Abstractions.Types;
using Models;
using Types;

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
    /// <param name="cancellable">Whether the player may decline to choose an ability.</param>
    /// <param name="cancellationToken">A cancellation token to observe for cancellation requests.</param>
    /// <returns>The player's chosen ability.</returns>
    public Task<AbilityId?> ChooseAbility(Player player, IEnumerable<AbilityId> abilities, bool cancellable = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the player to choose an action from an open game state.
    /// </summary>
    /// <param name="player">The player that needs to make the choice.</param>
    /// <param name="gameStateActions">A set actions the player can choose to make.</param>
    /// <param name="cancellationToken">A cancellation token to observe for cancellation requests.</param>
    /// <returns>The player's chosen game state action.</returns>
    public Task<IGameStateAction> ChooseOpenGameStateAction(Player player, IEnumerable<IGameStateAction> gameStateActions, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Asks the player to choose one of the following cards.
    /// </summary>
    /// <param name="player">The player that needs to make the choice.</param>
    /// <param name="cards">A set of cards the player can choose from.</param>
    /// <param name="cancellable">If the player can cancel the selection without choosing a character.</param>
    /// <param name="cancellationToken">A cancellation token to observe for cancellation requests.</param>
    /// <returns>The player's chosen card.</returns>
    public Task<GameCardId?> ChooseCard(Player player, IEnumerable<GameCardId> cards, bool cancellable = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the player to choose one of the following characters.
    /// </summary>
    /// <param name="player">The player that needs to make the choice.</param>
    /// <param name="characters">A set of characters the player can choose from.</param>
    /// <param name="cancellable">If the player can cancel the selection without choosing a character.</param>
    /// <param name="cancellationToken">A cancellation token to observe for cancellation requests.</param>
    /// <returns>The player's chosen character.</returns>
    public Task<GameCharacterId?> ChooseCharacter(Player player, IEnumerable<GameCharacterId> characters, bool cancellable = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the player to select 'Yes' or 'No' based on a prompt.
    /// </summary>
    /// <param name="player">The player that needs to make the decision.</param>
    /// <param name="activateAbilityString">The mapped string identifier to the translation dictionaries.</param>
    /// <returns>If the player selected 'Yes' to the prompt.</returns>
    public Task<bool> ChooseYesNo(Player player, int activateAbilityString);
}
