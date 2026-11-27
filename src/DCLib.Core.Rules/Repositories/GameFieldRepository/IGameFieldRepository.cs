namespace DCLib.Core.Rules.Repositories.GameFieldRepository;

using System.Collections.Generic;
using Abstractions.Models;
using Abstractions.Types;
using GameStateChangeTracker;
using Models;

/// <summary>
/// Repository for managing the structural state of cards and instances on the game field.
/// This repository tracks locations and ownership, but does not enforce game rules.
/// </summary>
internal interface IGameFieldRepository
{
    /// <summary>
    /// Adds a new card directly to a specific location on the field.
    /// Intended for token creation or other dynamic card generation.
    /// </summary>
    /// <param name="player">The owner of the card.</param>
    /// <param name="cardId">The card to add.</param>
    /// <param name="location">The location to place the card in.</param>
    [MutatesGameState]
    public void AddCard(Player player, GameCardId cardId, Location location);

    /// <summary>
    /// Initializes the game field for a player using their starting card pool.
    /// Cards are split into appropriate starting zones (e.g. Deck, DigiEgg Deck).
    /// </summary>
    /// <remarks>
    /// Should not be marked as mutating game state, as the game state has not been set up yet.
    /// </remarks>
    /// <param name="player">The player whose field is being initialized.</param>
    /// <param name="playerCards">The cards the player starts the game with.</param>
    public void AddPlayerField(Player player, IEnumerable<GameCard> playerCards);

    /// <summary>
    /// A method for clearing out saved characters that have been removed from the field.
    /// </summary>
    /// <remarks>
    /// Does not need to be marked as mutating game state, as the removed characters should not be affecting game state.
    /// They are only saved for retrieval until cleared.
    /// </remarks>
    /// <returns>The characters that have been cleared out since..</returns>
    public IEnumerable<GameCharacterId> ClearRemovedCharacters();

    /// <summary>
    /// Adds a new game character to the field at the specified location.
    /// </summary>
    /// <param name="player">The owner of the character.</param>
    /// <param name="characterId">The character to add.</param>
    /// <param name="location">The location to place the character in.</param>
    [MutatesGameState]
    public void AddCharacter(Player player, GameCharacterId characterId, Location location);

    /// <summary>
    /// Gets the current controller of a card.
    /// </summary>
    /// <param name="cardId">The unique identifier of the card.</param>
    /// <returns>The player that the card currently belongs to on the field.</returns>
    public Player? GetCardController(GameCardId cardId);

    /// <summary>
    /// Retrieves the current location of a card.
    /// </summary>
    /// <param name="cardId">The card to check.</param>
    /// <returns>The card's current location, or <see cref="Location.Unknown"/> if not found.</returns>
    public Location GetCardLocation(GameCardId cardId);

    /// <summary>
    /// Gets all cards currently in the player's deck.
    /// </summary>
    /// <param name="player">The player whose deck is being queried.</param>
    /// <returns>A collection of card IDs in the deck.</returns>
    public IEnumerable<GameCardId> GetCardsInDeck(Player player);

    /// <summary>
    /// Gets all cards currently in the player's DigiEgg deck.
    /// </summary>
    /// <param name="player">The player whose DigiEgg deck is being queried.</param>
    /// <returns>A collection of card IDs in the DigiEgg deck.</returns>
    public IEnumerable<GameCardId> GetCardsInDigiEggDeck(Player player);

    /// <summary>
    /// Gets all cards currently in the player's hand.
    /// </summary>
    /// <param name="player">The player whose hand is being queried.</param>
    /// <returns>A collection of card IDs in the hand.</returns>
    public IEnumerable<GameCardId> GetCardsInHand(Player player);

    /// <summary>
    /// Gets all cards currently in the player's security zone.
    /// </summary>
    /// <param name="player">The player whose security zone is being queried.</param>
    /// <returns>A collection of card IDs in the security zone.</returns>
    public IEnumerable<GameCardId> GetCardsInSecurity(Player player);

    /// <summary>
    /// Gets all cards currently in the player's trash.
    /// </summary>
    /// <param name="player">The player whose trash is being queried.</param>
    /// <returns>A collection of card IDs in the trash.</returns>
    public IEnumerable<GameCardId> GetCardsInTrash(Player player);

    /// <summary>
    /// Retrieves the current controller of a game character.
    /// </summary>
    /// <param name="characterId">The character to check.</param>
    /// <returns>The character's current controller.</returns>
    public Player? GetCharacterController(GameCharacterId characterId);

    /// <summary>
    /// Retrieves the current location of a game character.
    /// </summary>
    /// <param name="characterId">The character to check.</param>
    /// <returns>The character's current location, or <see cref="Location.Unknown"/> if not found.</returns>
    public Location GetCharacterLocation(GameCharacterId characterId);

    /// <summary>
    /// Gets all characters currently in the battle area.
    /// </summary>
    /// <param name="player">The player whose characters to check.</param>
    /// <returns>A collection of character Ids in the battle area.</returns>
    public IEnumerable<GameCharacterId> GetCharactersInBattleArea(Player player);

    /// <summary>
    /// Gets all characters currently in the breeding area.
    /// </summary>
    /// <param name="player">The player whose characters to check.</param>
    /// <returns>A collection of character Ids in the breeding area.</returns>
    public IEnumerable<GameCharacterId> GetCharactersInBreedingArea(Player player);

    /// <summary>
    /// Moves a card to a new location on the field.
    /// The repository performs the structural move only; legality is enforced elsewhere.
    /// </summary>
    /// <param name="cardId">The card to move.</param>
    /// <param name="newLocation">The destination location.</param>
    /// <param name="index"></param>
    /// <returns>True if the move succeeded; otherwise false.</returns>
    [MutatesGameState]
    public bool MoveCard(GameCardId cardId, Location newLocation, int index = FieldIndex.Last);

    /// <summary>
    /// Moves a game character to a new location (e.g. Breeding Area to Battle Area).
    /// </summary>
    /// <param name="characterId">The character to move.</param>
    /// <param name="newLocation">The destination location.</param>
    /// <returns>True if the move succeeded; otherwise false.</returns>
    [MutatesGameState]
    public bool MoveCharacter(GameCharacterId characterId, Location newLocation);

    /// <summary>
    /// Completely removes a card from the game field.
    /// Used when cards leave play permanently or tokens expire.
    /// </summary>
    /// <param name="cardId">The card to remove.</param>
    [MutatesGameState]
    public bool RemoveCard(GameCardId cardId);

    /// <summary>
    /// Removes a game character from the field.
    /// Any associated cards are expected to be handled by higher-level services.
    /// </summary>
    /// <param name="characterId">The character to remove.</param>
    [MutatesGameState]
    public bool RemoveCharacter(GameCharacterId characterId);

    /// <summary>
    /// Reveals a card in any zone, including the trash (which is face-up, but a card can still be revealed there) and a character's stack on the field. The card has not moved, so <see cref="GetCardLocation"/> still
    /// includes its zone, with <see cref="Location.Revealed"/> added. While it is revealed it is not returned by the <c>GetCardsIn...</c> queries,
    /// so it is not counted in its zone and cannot be targeted. It keeps its position in the zone.
    /// </summary>
    /// <param name="cardId">The card to reveal.</param>
    /// <returns>
    /// <c>true</c> if the card is now revealed. <c>false</c> if the card does not exist or is already revealed.
    /// </returns>
    [MutatesGameState]
    public bool RevealCard(GameCardId cardId);

    /// <summary>
    /// Ends the reveal of a card that has not moved. It is counted in its zone again, in the position it had.
    /// Moving the card with <see cref="MoveCard"/> or <see cref="RemoveCard"/> also ends the reveal, so this is only for a card that stays where it is.
    /// </summary>
    /// <param name="cardId">The card to stop revealing.</param>
    /// <returns><c>true</c> if the card was revealed and now is not; otherwise <c>false</c>.</returns>
    [MutatesGameState]
    public bool UnrevealCard(GameCardId cardId);

    /// <summary>
    /// Shuffles the player's deck, and re-organises the cards in a random order.
    /// </summary>
    /// <remarks>Not marked is mutating game state, as generally an effect that relies on the order of the deck would be an illegal effect.</remarks>
    /// <param name="player">The player whose deck will be shuffled.</param>
    public void ShuffleDeck(Player player);
}