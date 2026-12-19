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
    /// Returns the specified characters to the hand. Each top card moves to the hand and the rest of its stack and its links are trashed.
    /// </summary>
    /// <param name="characters">The characters to return.</param>
    /// <param name="reason">The reason for the move. If none is given, the reason of the currently activating ability is used.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing how many characters were returned.</returns>
    public Task<int> CharactersToHand(IEnumerable<GameCharacterId> characters, Reason reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves individual cards to the hand. Unlike <see cref="CharactersToHand"/>, only the cards given move and nothing is trashed.
    /// </summary>
    /// <remarks>
    /// If a card is the top card of a character with digivolution cards beneath it, the next card becomes the character's top card
    /// and the character stays on the field. A character's only card cannot be moved this way, and that card is not counted.
    /// </remarks>
    /// <param name="cards">The cards to move.</param>
    /// <param name="reason">The reason for the move. If none is given, the reason of the currently activating ability is used.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing how many cards were moved.</returns>
    public Task<int> MoveCardsToHand(IEnumerable<GameCardId> cards, Reason reason, CancellationToken cancellationToken = default);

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
    /// <param name="facing">How the cards are placed. <c>null</c> uses the default of security (face-down). <see cref="CardFacing.FaceUp"/> or <see cref="CardFacing.FaceDown"/> overrides it.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing how many of the cards were placed in security. Cards that could not be (for example an effect prevents it) are not counted.</returns>
    public Task<int> AddSecurity(
        IReadOnlyList<GameCardId> cards,
        Player player,
        Reason reason,
        int index = 0,
        CardFacing? facing = null,
        CancellationToken cancellationToken = default);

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
    /// Trashes cards, wherever they are.
    /// </summary>
    /// <param name="cards">The cards to trash.</param>
    /// <param name="reason">Why they are trashed.</param>
    /// <returns>How many cards were trashed.</returns>
    public int TrashCards(IReadOnlyList<GameCardId> cards, Reason reason);

    /// <summary>
    /// Draws cards from the top of a player's deck into their hand, one after another.
    /// </summary>
    /// <remarks>
    /// Asynchronous like the other actions, so that drawing can open an interrupt window without changing this signature.
    /// Drawing stops when the deck runs out. It does not itself end the game.
    /// </remarks>
    /// <param name="player">The player who draws.</param>
    /// <param name="count">How many cards to draw.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing how many cards were drawn, which is less than <paramref name="count"/> when the deck runs out.</returns>
    public Task<int> DrawCards(Player player, int count, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reveals cards where they are, without moving them.
    /// </summary>
    /// <remarks>
    /// A revealed card is not part of the contents of the zone it is in, so it is not counted and cannot be targeted, but its location is still that zone.
    /// It stays revealed until <see cref="UnrevealCards"/> is called or the card moves. Applied effects still affect it.
    /// Any card can be revealed, in any zone (including the trash and a character's stack).
    /// Synchronous: revealing only records the state, and nothing can interrupt it.
    /// </remarks>
    /// <param name="cards">The cards to reveal.</param>
    /// <returns>How many cards were newly revealed. A card that is already revealed, or does not exist, is not counted.</returns>
    public int RevealCards(IReadOnlyList<GameCardId> cards);

    /// <summary>
    /// Ends the reveal of cards without moving them. They become part of their zone's contents again, in the position they had.
    /// </summary>
    /// <param name="cards">The cards whose reveal should end.</param>
    /// <returns>How many cards stopped being revealed. A card that is not revealed is not counted.</returns>
    public int UnrevealCards(IReadOnlyList<GameCardId> cards);
}
