namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;
using Models;

/// <summary>
/// The public API for getting information about the current game state.
/// </summary>
public partial interface IGameStateService
{
    /// <summary>
    /// Prompts the player to select a target character from the game state, based on the provided filter function and other parameters.
    /// </summary>
    /// <param name="player">The player who will be prompted to select a target.</param>
    /// <param name="filterFunc">A function that determines which characters are valid targets.</param>
    /// <param name="playerLocation">The location of characters belonging to the player.</param>
    /// <param name="opponentLocation">The location of characters belonging to the opponent.</param>
    /// <param name="min">The minimum number of characters that must be selected.</param>
    /// <param name="max">The maximum number of characters that can be selected.</param>
    /// <param name="exclude">Characters that cannot be chosen.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A subset of the characters that could be selected.</returns>
    public Task<IReadOnlyList<GameCharacterId>> SelectTargetCharacter(
        Player player,
        Func<GameCharacterId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        int min,
        int max,
        IReadOnlyList<GameCharacterId> exclude,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Prompts the player to select target cards from the game state, based on the provided filter function and other parameters.
    /// </summary>
    /// <param name="player">The player who will be prompted to select the cards.</param>
    /// <param name="filterFunc">A function that determines which cards are valid targets.</param>
    /// <param name="playerLocation">The location of cards belonging to the player.</param>
    /// <param name="opponentLocation">The location of cards belonging to the opponent.</param>
    /// <param name="min">The minimum number of cards that must be selected.</param>
    /// <param name="max">The maximum number of cards that can be selected.</param>
    /// <param name="exclude">Cards that cannot be chosen.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The selected cards.</returns>
    public Task<IReadOnlyList<GameCardId>> SelectTargetCard(
        Player player,
        Func<GameCardId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        int min,
        int max,
        IReadOnlyList<GameCardId> exclude,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the characters in the given locations (relative to <paramref name="player"/>) that satisfy the filter.
    /// </summary>
    /// <param name="player">The reference player.</param>
    /// <param name="filterFunc">A function that determines which characters match.</param>
    /// <param name="playerLocation">The location of characters belonging to the player.</param>
    /// <param name="opponentLocation">The location of characters belonging to the opponent.</param>
    /// <param name="exclude">Characters that are left out.</param>
    /// <returns>The matching characters.</returns>
    public IReadOnlyList<GameCharacterId> GetMatchingCharacters(
        Player player,
        Func<GameCharacterId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        IReadOnlyList<GameCharacterId> exclude);

    /// <summary>
    /// Gets the cards in the given locations (relative to <paramref name="player"/>) that satisfy the filter.
    /// </summary>
    /// <param name="player">The reference player.</param>
    /// <param name="filterFunc">A function that determines which cards match.</param>
    /// <param name="playerLocation">The location of cards belonging to the player.</param>
    /// <param name="opponentLocation">The location of cards belonging to the opponent.</param>
    /// <param name="exclude">Cards that are left out.</param>
    /// <returns>The matching cards.</returns>
    public IReadOnlyList<GameCardId> GetMatchingCards(
        Player player,
        Func<GameCardId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        IReadOnlyList<GameCardId> exclude);
}
