namespace DCLib.Core.Rules.Repositories.GameCharacterRepository;

using System.Collections.Generic;
using Abstractions.Models;
using Abstractions.Types;

/// <summary>
/// Repository interface for managing <see cref="GameCharacter"/> objects on the field.
/// Handles creation, removal, digivolution, top card manipulation, linked cards, and suspension state.
/// </summary>
internal interface IGameCharacterRepository
{
    /// <summary>
    /// Adds a card as the bottom digivolution card of the character.
    /// </summary>
    /// <param name="gameCharacterId">The character to add the card to.</param>
    /// <param name="cardId">The card to add to the character.</param>
    /// <returns>If adding the card was successful.</returns>
    public bool AddBottomDigivolutionCard(GameCharacterId gameCharacterId, GameCardId cardId);

    /// <summary>
    /// Adds a new top card to the specified character, moving the current top card to the stack.
    /// </summary>
    /// <param name="gameCharacterId">The character to add the card to.</param>
    /// <param name="newTop">The new card to act as the character itself.</param>
    /// <returns>If adding the card was successful.</returns>
    public bool AddTopCard(GameCharacterId gameCharacterId, GameCardId newTop);
    
    /// <summary>
    /// Adds a card as the top digivolution card of the character.
    /// </summary>
    /// <param name="gameCharacterId">The character to add the card to.</param>
    /// <param name="cardId">The card to add to the character.</param>
    /// <returns>If adding the card was successful.</returns>
    public bool AddTopDigivolutionCard(GameCharacterId gameCharacterId, GameCardId cardId);

    /// <summary>
    /// Adds a linked card to the character.
    /// Returns false if maximum linked cards have been reached.
    /// </summary>
    /// <param name="characterId">The character to add the card to.</param>
    /// <param name="cardId">The card to add to the character.</param>
    /// <returns>If adding the card to the links was successful.</returns>
    public bool AddLinkedCard(GameCharacterId characterId, GameCardId cardId);
    
    /// <summary>
    /// Creates a new game character with the specified top card.
    /// </summary>
    /// <param name="topCardId">The card to act as the card.</param>
    /// <returns>The character that was created for the card.</returns>
    public GameCharacter Create(GameCardId topCardId);

    /// <summary>
    /// Retrieves a single game character by its ID.
    /// Returns null if not found.
    /// </summary>
    /// <param name="characterId">The unique identifier of the character.</param>
    /// <returns>The character with the identifier.</returns>
    public GameCharacter? Get(GameCharacterId characterId);
    
    /// <summary>
    /// Retrieves all game characters currently stored in the repository.
    /// </summary>
    /// <returns>All characters that have been created during the game.</returns>
    public IEnumerable<GameCharacter> GetAll();
    
    /// <summary>
    /// Retrieves the specific character that a card is a part of.
    /// </summary>
    /// <param name="cardId">The card's unique identifier.</param>
    /// <returns>The game character that card is a part of.</returns>
    public GameCharacter? GetCharacterFromCard(GameCardId cardId);
    
    /// <summary>
    /// Retrieves the linked card IDs of the specified character.
    /// </summary>
    /// <param name="characterId">The character to retrieve the linked cards from.</param>
    /// <returns>A list of cards linked to a character.</returns>
    public IReadOnlyList<GameCardId>? GetLinkedCards(GameCharacterId characterId);

    /// <summary>
    /// Gets the top card of a game character.
    /// </summary>
    /// <param name="gameCharacterId">The game character to get the top card for.</param>
    /// <returns>The top card of the game character provided.</returns>
    public GameCardId? GetTopCard(GameCharacterId gameCharacterId);

    /// <summary>
    /// Retrieves multiple characters by their IDs.
    /// </summary>
    /// <param name="characterIds">A collection of character ids to retrieve the characters for.</param>
    /// <returns>All the characters with the particular identifiers.</returns>
    public IEnumerable<GameCharacter> GetValues(params GameCharacterId[] characterIds);
    
    /// <summary>
    /// Removes a game character from the repository.
    /// Returns true if the character was successfully removed.
    /// </summary>
    /// <param name="characterId">The character to remove from the game.</param>
    /// <returns>If removing the character was successful.</returns>
    public bool Remove(GameCharacterId characterId);
    
    /// <summary>
    /// Removes the top <paramref name="count"/> digivolution cards from the character stack.
    /// </summary>
    /// <param name="characterId">The character to remove digivolution cards from.</param>
    /// <param name="count">The number of cards to remove from the digivolution cards.</param>
    /// <returns>A list of cards removed from the character.</returns>
    public IReadOnlyList<GameCardId>? RemoveTopDigivolutionCards(GameCharacterId characterId, int count);
    
    /// <summary>
    /// Removes the bottom <paramref name="count"/> digivolution cards from the character stack.
    /// </summary>
    /// <param name="characterId">The character to remove digivolution cards from.</param>
    /// <param name="count">The number of cards to remove from the digivolution cards.</param>
    /// <returns>A list of cards removed from the character.</returns>
    public IReadOnlyList<GameCardId>? RemoveBottomDigivolutionCards(GameCharacterId characterId, int count);
    
    /// <summary>
    /// Removes a specific digivolution card from the character stack.
    /// Returns true if the card was removed, false if not found, or null if character does not exist.
    /// </summary>
    /// <param name="characterId">The character to remove digivolution cards from.</param>
    /// <param name="cardId">The specific card to remove from the digivolution stack.</param>
    /// <returns>If the card was removed from the character's digivolution cards.</returns>
    public bool? RemoveDigivolutionCard(GameCharacterId characterId, GameCardId cardId);
    
    /// <summary>
    /// Removes a specific linked card from the character.
    /// Returns true if successful, false if the card is not linked, or null if the character does not exist.
    /// </summary>
    /// <param name="characterId">The character to remove the linked card from.</param>
    /// <param name="cardId">The specific card to remove from the link stack.</param>
    /// <returns>If the card was removed from the character's links.</returns>
    public bool? RemoveLinkedCard(GameCharacterId characterId, GameCardId cardId);
    
    /// <summary>
    /// Removes the top card from the character stack, keeping the rest intact.
    /// Returns true if successful.
    /// </summary>
    /// <param name="characterId">The unique identifier of the character to remove the top card from.</param>
    /// <returns>The card that was removed from the character.</returns>
    public GameCardId? RemoveTopCard(GameCharacterId characterId);

    /// <summary>
    /// Sets the suspended state of the specified character.
    /// </summary>
    /// <param name="characterId">The character to change to suspended or unsuspended.</param>
    /// <param name="suspended">If the character should become the suspended position.</param>
    /// <returns>If the character's suspended state has changed.</returns>
    public bool SetSuspended(GameCharacterId characterId, Position suspended);
    public IEnumerable<GameCardId>? GetDigivolutionCards(GameCharacterId characterId);
    public IEnumerable<GameCardId>? GetAllCardsInCharacter(GameCharacterId characterId);
}
