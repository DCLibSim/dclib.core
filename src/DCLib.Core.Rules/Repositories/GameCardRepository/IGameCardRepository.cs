namespace DCLib.Core.Rules.Repositories.GameCardRepository;

using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Data;
using GameStateChangeTracker;

internal interface IGameCardRepository
{
    /// <summary>
    /// Creates a new game card based on existing card data and assigns it to an owner.
    /// </summary>
    /// <param name="card">The card data.</param>
    /// <param name="owner">The player which the card is initialized for.</param>
    /// <returns>The <see cref="GameCard"/> that was created from the Card.</returns>
    [MutatesGameState]
    public GameCard Add(Card card, Player owner);
    
    /// <summary>
    /// Gets the field identifiers that are still active out of a list of field identifiers.
    /// </summary>
    /// <param name="fieldIds">A list of field identifiers to check for activity.</param>
    /// <returns>A list of the field identifiers that were parsed in and still active.</returns>
    public IEnumerable<CardFieldId> CheckActiveFieldIds(IEnumerable<CardFieldId> fieldIds);

    /// <summary>
    /// Gets a card by its unique field identifier.
    /// </summary>
    /// <param name="cardId">The unique identifier of the card.</param>
    /// <returns>A nullable game card if the unique identifier is found.</returns>
    public GameCard? Get(GameCardId cardId);
    
    /// <summary>
    /// Gets the card from the card's field identifier instead of the global identifier.
    /// </summary>
    /// <param name="fieldId">The field identifier for a card.</param>
    /// <returns>A nullable game card if the unique identifier is found.</returns>
    public GameCard? GetFromFieldId(CardFieldId fieldId);

    /// <summary>
    /// Gets multiple cards by their unique field identifiers.
    /// </summary>
    /// <param name="cardIds">A collection of unique identifiers.</param>
    /// <returns>A collection of game cards that were found.</returns>
    public IEnumerable<GameCard> GetValues(params GameCardId[] cardIds);

    /// <summary>
    /// Removes a card by its unique identifier.
    /// Should only be used for tokens or other pseudo-cards.
    /// </summary>
    /// <param name="cardId">The unique identifier of the card to remove.</param>
    [MutatesGameState]
    public bool Remove(GameCardId cardId);

    /// <summary>
    /// Resets the field identifier of the card.
    /// This is used when the card is moved between zones.
    /// </summary>
    /// <param name="cardId"></param>
    /// <returns></returns>
    [MutatesGameState]
    public bool ResetFieldId(GameCardId cardId);

    /// <summary>
    /// Sets whether the card is face-up in its zone. This is separate from a card being revealed.
    /// The repository only stores the flag. Which state a zone defaults to (for example, trash is face-up and hand is face-down)
    /// is decided by the callers that move cards.
    /// </summary>
    /// <param name="cardId">The unique identifier of the card.</param>
    /// <param name="isFaceUp">Whether the card is face-up.</param>
    /// <returns><c>true</c> if the card was found; otherwise <c>false</c>.</returns>
    [MutatesGameState]
    public bool SetFaceUp(GameCardId cardId, bool isFaceUp);
}