namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;
using Models;

/// <summary>
/// The choices a player is asked to make: the engine gives the client a list, and the player answers with their pick.
/// </summary>
public partial interface IGameStateService
{
    /// <summary>
    /// Prompts the player to choose between <paramref name="min"/> and <paramref name="max"/> of the given abilities.
    /// </summary>
    /// <remarks>
    /// When exactly <paramref name="min"/> abilities can be chosen, they are all returned without asking. Choices past the minimum can be declined,
    /// which ends the selection.
    /// </remarks>
    /// <param name="player">The player who chooses.</param>
    /// <param name="abilities">The abilities to choose from.</param>
    /// <param name="min">The minimum number of abilities that must be chosen.</param>
    /// <param name="max">The maximum number of abilities that can be chosen.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns>The chosen abilities, in the order they were chosen.</returns>
    public Task<IReadOnlyList<AbilityId>> SelectAbility(
        Player player,
        IReadOnlyList<AbilityId> abilities,
        int min,
        int max,
        CancellationToken cancellationToken = default);
}
