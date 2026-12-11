namespace DCLib.Core.Rules.GameplayServices.Selection;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Asks a player to choose from a list of abilities, cards or characters that the caller has already worked out.
/// </summary>
/// <remarks>
/// This service only runs the choosing: it does not decide what can be chosen. Callers (the public <c>GameStateService</c>, or any other service
/// that needs the player to choose) find their candidates first, then pass them in. It reads no game state, and so depends on
/// <see cref="Abstractions.Services.GameMessageService.IGameMessageService"/> alone.
/// <para>
/// All three methods follow the same rules. If fewer candidates than <c>min</c> are given, an <see cref="InvalidOperationException"/> is thrown.
/// If exactly <c>min</c> candidates are given, they are all returned without asking. Otherwise the player is asked once for each choice up to
/// <c>max</c> (or the number of candidates), and the choices past <c>min</c> can be declined, which ends the selection.
/// </para>
/// </remarks>
internal interface ISelectionService
{
    /// <summary>Asks the player to choose between <paramref name="min"/> and <paramref name="max"/> of the abilities.</summary>
    /// <param name="player">The player who chooses.</param>
    /// <param name="abilities">The abilities to choose from.</param>
    /// <param name="min">The minimum number that must be chosen.</param>
    /// <param name="max">The maximum number that can be chosen.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>The chosen abilities, in the order they were chosen.</returns>
    Task<IReadOnlyList<AbilityId>> SelectAbilities(
        Player player,
        IReadOnlyList<AbilityId> abilities,
        int min,
        int max,
        CancellationToken cancellationToken = default);

    /// <summary>Asks the player to choose between <paramref name="min"/> and <paramref name="max"/> of the cards.</summary>
    /// <param name="player">The player who chooses.</param>
    /// <param name="cards">The cards to choose from.</param>
    /// <param name="min">The minimum number that must be chosen.</param>
    /// <param name="max">The maximum number that can be chosen.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>The chosen cards, in the order they were chosen.</returns>
    Task<IReadOnlyList<GameCardId>> SelectCards(
        Player player,
        IReadOnlyList<GameCardId> cards,
        int min,
        int max,
        CancellationToken cancellationToken = default);

    /// <summary>Asks the player to choose between <paramref name="min"/> and <paramref name="max"/> of the characters.</summary>
    /// <param name="player">The player who chooses.</param>
    /// <param name="characters">The characters to choose from.</param>
    /// <param name="min">The minimum number that must be chosen.</param>
    /// <param name="max">The maximum number that can be chosen.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>The chosen characters, in the order they were chosen.</returns>
    Task<IReadOnlyList<GameCharacterId>> SelectCharacters(
        Player player,
        IReadOnlyList<GameCharacterId> characters,
        int min,
        int max,
        CancellationToken cancellationToken = default);
}
