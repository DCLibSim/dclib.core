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
/// <para>
/// The group methods (<see cref="SelectCardGroup"/>, <see cref="SelectCharacterGroup"/>) choose a set that has to satisfy a requirement as a
/// whole, such as "all different names". They follow the same rules, except that the player is only offered a candidate if some valid group still
/// contains it together with the earlier choices, and can only decline once the choices so far are a valid group.
/// </para>
/// </remarks>
internal interface ISelectionService
{
    /// <summary>Asks the player to choose between <paramref name="min"/> and <paramref name="max"/> of the abilities.</summary>
    /// <param name="player">The player who chooses.</param>
    /// <param name="from">The abilities to choose from.</param>
    /// <param name="min">The minimum number that must be chosen.</param>
    /// <param name="max">The maximum number that can be chosen.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>The chosen abilities, in the order they were chosen.</returns>
    public Task<IReadOnlyList<AbilityId>> SelectAbilities(Player player, IReadOnlyList<AbilityId> from, int min, int max, CancellationToken cancellationToken = default);

    /// <summary>Asks the player to choose between <paramref name="min"/> and <paramref name="max"/> of the cards.</summary>
    /// <param name="player">The player who chooses.</param>
    /// <param name="from">The cards to choose from.</param>
    /// <param name="min">The minimum number that must be chosen.</param>
    /// <param name="max">The maximum number that can be chosen.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>The chosen cards, in the order they were chosen.</returns>
    public Task<IReadOnlyList<GameCardId>> SelectCards(Player player, IReadOnlyList<GameCardId> from, int min, int max, CancellationToken cancellationToken = default);

    /// <summary>Asks the player to choose between <paramref name="min"/> and <paramref name="max"/> of the characters.</summary>
    /// <param name="player">The player who chooses.</param>
    /// <param name="from">The characters to choose from.</param>
    /// <param name="min">The minimum number that must be chosen.</param>
    /// <param name="max">The maximum number that can be chosen.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>The chosen characters, in the order they were chosen.</returns>
    public Task<IReadOnlyList<GameCharacterId>> SelectCharacters(
        Player player,
        IReadOnlyList<GameCharacterId> from,
        int min,
        int max,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the player to choose between <paramref name="min"/> and <paramref name="max"/> of the cards, such that the chosen cards together
    /// satisfy <paramref name="groupCheck"/>.
    /// </summary>
    /// <param name="player">The player who chooses.</param>
    /// <param name="from">The cards to choose from.</param>
    /// <param name="groupCheck">
    /// Whether a set of cards is an acceptable selection. It is called for every combination of the candidates, in the candidates' order, before the
    /// player is first asked, and is never called with fewer than <paramref name="min"/> (or one) card, or more than <paramref name="max"/>.
    /// </param>
    /// <param name="min">The minimum number that must be chosen.</param>
    /// <param name="max">The maximum number that can be chosen.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>The chosen cards, in the order they were chosen.</returns>
    /// <exception cref="Abstractions.Exceptions.InvalidGameOperationException">
    /// There are fewer candidates than <paramref name="min"/>, no combination satisfies <paramref name="groupCheck"/> (unless <paramref name="min"/>
    /// is zero, which allows choosing nothing).
    /// </exception>
    public Task<IReadOnlyList<GameCardId>> SelectCardGroup(
        Player player,
        IReadOnlyList<GameCardId> from,
        Func<IReadOnlyList<GameCardId>, bool> groupCheck,
        int min,
        int max,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the player to choose between <paramref name="min"/> and <paramref name="max"/> of the characters, such that the chosen characters
    /// together satisfy <paramref name="groupCheck"/>.
    /// </summary>
    /// <param name="player">The player who chooses.</param>
    /// <param name="from">The characters to choose from.</param>
    /// <param name="groupCheck">Whether a set of characters is an acceptable selection, as for <see cref="SelectCardGroup"/>.</param>
    /// <param name="min">The minimum number that must be chosen.</param>
    /// <param name="max">The maximum number that can be chosen.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>The chosen characters, in the order they were chosen.</returns>
    /// <exception cref="Abstractions.Exceptions.InvalidGameOperationException">As for <see cref="SelectCardGroup"/>.</exception>
    public Task<IReadOnlyList<GameCharacterId>> SelectCharacterGroup(
        Player player,
        IReadOnlyList<GameCharacterId> from,
        Func<IReadOnlyList<GameCharacterId>, bool> groupCheck,
        int min,
        int max,
        CancellationToken cancellationToken = default);
}
