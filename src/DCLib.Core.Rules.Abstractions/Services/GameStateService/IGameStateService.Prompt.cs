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
    /// Prompts the player to select cards from <paramref name="from"/> that together satisfy <paramref name="groupCheck"/>, such as "all different
    /// names". The player is only offered a card if a valid group still contains it with the earlier choices, and can only stop once the choices
    /// so far are a valid group.
    /// </summary>
    /// <param name="player">The player who will be prompted to select the cards.</param>
    /// <param name="from">The cards that can be chosen. These are not filtered by location.</param>
    /// <param name="groupCheck">
    /// Whether a set of cards is an acceptable selection. It is called for each combination of <paramref name="from"/> of a valid size before the
    /// player is first prompted, so the caller can be a script that is still inside its call.
    /// </param>
    /// <param name="min">The minimum number of cards that must be selected.</param>
    /// <param name="max">The maximum number of cards that can be selected.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The selected cards, which satisfy <paramref name="groupCheck"/> (or none, when <paramref name="min"/> is zero).</returns>
    /// <exception cref="Exceptions.InvalidGameOperationException">
    /// Too few cards, or no valid group among them.
    /// </exception>
    public Task<IReadOnlyList<GameCardId>> SelectCardGroup(
        Player player,
        IReadOnlyList<GameCardId> from,
        Func<IReadOnlyList<GameCardId>, bool> groupCheck,
        int min,
        int max,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Prompts the player to select characters from <paramref name="from"/> that together satisfy <paramref name="groupCheck"/>,
    /// as <see cref="SelectCardGroup"/> does for cards.
    /// </summary>
    /// <param name="player">The player who will be prompted to select the characters.</param>
    /// <param name="from">The characters that can be chosen. These are not filtered by location.</param>
    /// <param name="groupCheck">Whether a set of characters is an acceptable selection.</param>
    /// <param name="min">The minimum number of characters that must be selected.</param>
    /// <param name="max">The maximum number of characters that can be selected.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The selected characters, which satisfy <paramref name="groupCheck"/> (or none, when <paramref name="min"/> is zero).</returns>
    /// <exception cref="Exceptions.InvalidGameOperationException">As for <see cref="SelectCardGroup"/>.</exception>
    public Task<IReadOnlyList<GameCharacterId>> SelectCharacterGroup(
        Player player,
        IReadOnlyList<GameCharacterId> from,
        Func<IReadOnlyList<GameCharacterId>, bool> groupCheck,
        int min,
        int max,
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
