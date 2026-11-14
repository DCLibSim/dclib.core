namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using AbilityService.Models;
using Abstractions.Types;
using Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Deletes (DigiCa terminology) the specified characters.
    /// </summary>
    /// <param name="characters">The characters to delete.</param>
    /// <param name="reason">The reason for deletion.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing how many characters were deleted.</returns>
    public Task<int> DeleteCharacters(IEnumerable<GameCharacterId> characters, Reason reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Places cards into a player's security stack, one after another.
    /// </summary>
    /// <remarks>
    /// If a card is the top card of a character with digivolution cards beneath it, the next card becomes the character's top card
    /// and the character stays on the field. A character's only card cannot be placed in security this way, and that card is not counted.
    /// </remarks>
    /// <param name="cards">The cards to place in security, in order. Each must be controlled by <paramref name="player"/>.</param>
    /// <param name="player">The player whose security stack receives the cards.</param>
    /// <param name="reason">The reason for the move. If none is given, the reason of the currently activating ability is used.</param>
    /// <param name="index">The position of the first card: 0 is the top, a larger number is that far down, and a negative number (or one past the end) is the bottom. Later cards follow it in order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing how many of the cards were placed in security. Cards that could not be (for example an effect prevents it) are not counted.</returns>
    public Task<int> AddSecurity(IReadOnlyList<GameCardId> cards, Player player, Reason reason, int index = 0, CancellationToken cancellationToken = default);

    /// <summary>
    /// Prevents a character's deletion while the deletion's interrupt window is open. Called from an interrupting ability's operation.
    /// </summary>
    /// <remarks>
    /// Synchronous: it only records the cancellation on the open window, and nothing can interrupt that.
    /// </remarks>
    /// <param name="character">The character that is about to be deleted.</param>
    /// <returns>True if the deletion was prevented for the character; false if no deletion window is open for it, or it was already prevented.</returns>
    public bool PreventDeletion(GameCharacterId character);

    /// <summary>
    /// Adds all triggered abilities, and runs all event hooks for the triggered event.
    /// </summary>
    /// <param name="eventProperties">The properties of the event.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing completion.</returns>
    public Task RaiseEvent(EventProperties eventProperties, CancellationToken cancellationToken = default);
}
