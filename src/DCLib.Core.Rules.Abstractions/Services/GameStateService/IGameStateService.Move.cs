namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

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
    /// Places a card into a player's security stack.
    /// </summary>
    /// <remarks>
    /// If the card is the top card of a character with digivolution cards beneath it, the next card becomes the character's top card
    /// and the character stays on the field. A character's only card cannot be placed in security this way, and the call returns false.
    /// </remarks>
    /// <param name="card">The card to place in security.</param>
    /// <param name="player">The player whose security stack receives the card. Must be the card's controller.</param>
    /// <param name="reason">The reason for the move. If none is given, the reason of the currently activating ability is used.</param>
    /// <param name="index">The position in the stack: 0 is the top, a larger number is that far down, and a negative number (or one past the end) is the bottom.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that is true if the card was placed in security, and false if it could not be (for example an effect prevents it).</returns>
    public Task<bool> AddSecurity(GameCardId card, Player player, Reason reason, int index = 0, CancellationToken cancellationToken = default);

    /// <summary>
    /// Prevents a character's deletion while the deletion's interrupt window is open. Called from an interrupting ability's operation.
    /// </summary>
    /// <remarks>
    /// Synchronous: it only records the cancellation on the open window, and nothing can interrupt that.
    /// </remarks>
    /// <param name="character">The character that is about to be deleted.</param>
    /// <returns>True if the deletion was prevented for the character; false if no deletion window is open for it, or it was already prevented.</returns>
    public bool PreventDeletion(GameCharacterId character);
}
