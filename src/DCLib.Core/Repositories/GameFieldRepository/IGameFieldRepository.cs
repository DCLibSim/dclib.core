namespace DCLib.Core.Repositories.GameFieldRepository;

using Data.Types;
using Game.Models;
using System.Collections.Generic;
using Game;

/// <summary>
/// Repository for managing the state of cards and instances on the game field.
/// Handles locations of cards, player zones, and instance placement.
/// </summary>
internal interface IGameFieldRepository
{
    /// <summary>
    /// Initializes the game field for a player with their starting cards.
    /// </summary>
    /// <param name="player">The player to set up the field for.</param>
    /// <param name="playerCards">The cards that the player is starting off with in their deck.</param>
    public void AddPlayerField(Player player, IEnumerable<GameCard> playerCards);
    
    /// <summary>
    /// Gets all cards currently in the player's deck.
    /// </summary>
    public IEnumerable<GameCardId> GetCardsInDeck(Player player);

    /// <summary>
    /// Gets all cards currently in the player's DigiEgg deck.
    /// </summary>
    public IEnumerable<GameCardId> GetCardsInDigiEggDeck(Player player);

    /// <summary>
    /// Gets all cards currently in the player's hand.
    /// </summary>
    public IEnumerable<GameCardId> GetCardsInHand(Player player);

    /// <summary>
    /// Gets all cards currently in the player's security zone.
    /// </summary>
    public IEnumerable<GameCardId> GetCardsInSecurity(Player player);

    /// <summary>
    /// Gets all cards currently in the player's trash zone.
    /// </summary>
    public IEnumerable<GameCardId> GetCardsInTrash(Player player);

    /// <summary>
    /// Moves a card to a new location.
    /// The repository updates internal state, but rules (like stacking or zone limits) are enforced elsewhere.
    /// </summary>
    /// <param name="cardId">The card to move.</param>
    /// <param name="newLocation">The target location.</param>
    /// <returns>True if the move succeeded, false otherwise.</returns>
    public bool MoveCard(GameCardId cardId, Location newLocation);

    /// <summary>
    /// Retrieves the current location of a card.
    /// </summary>
    /// <param name="cardId">The card to check.</param>
    /// <returns>The card's current location, or Location.Unknown if not found.</returns>
    public Location GetCardLocation(GameCardId cardId);

    /// <summary>
    /// Retrieves the current location of a game instance.
    /// </summary>
    /// <param name="instanceId">The instance to check.</param>
    /// <returns>The instance's current location, or Location.Unknown if not found.</returns>
    public Location GetInstanceLocation(GameInstanceId instanceId);

    /// <summary>
    /// Moves a game instance to a new location (e.g., BreedingArea or BattleArea).
    /// </summary>
    /// <param name="instanceId">The instance to move.</param>
    /// <param name="newLocation">The target location.</param>
    /// <returns>True if the move succeeded, false otherwise.</returns>
    public bool MoveInstance(GameInstanceId instanceId, Location newLocation);
}
