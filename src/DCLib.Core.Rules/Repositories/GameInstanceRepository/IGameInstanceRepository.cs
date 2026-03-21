namespace DCLib.Core.Rules.Repositories.GameInstanceRepository;

using System.Collections.Generic;
using Abstractions.Models;
using Abstractions.Types;

/// <summary>
/// Repository interface for managing <see cref="GameInstance"/> objects on the field.
/// Handles creation, removal, digivolution, top card manipulation, linked cards, and suspension state.
/// </summary>
internal interface IGameInstanceRepository
{
    /// <summary>
    /// Adds a card as the bottom digivolution card of the instance.
    /// </summary>
    /// <param name="gameInstanceId">The instance to add the card to.</param>
    /// <param name="cardId">The card to add to the instance.</param>
    /// <returns>If adding the card was successful.</returns>
    public bool AddBottomDigivolutionCard(GameInstanceId gameInstanceId, GameCardId cardId);

    /// <summary>
    /// Adds a new top card to the specified instance, moving the current top card to the stack.
    /// </summary>
    /// <param name="gameInstanceId">The instance to add the card to.</param>
    /// <param name="newTop">The new card to act as the instance itself.</param>
    /// <returns>If adding the card was successful.</returns>
    public bool AddTopCard(GameInstanceId gameInstanceId, GameCardId newTop);
    
    /// <summary>
    /// Adds a card as the top digivolution card of the instance.
    /// </summary>
    /// <param name="gameInstanceId">The instance to add the card to.</param>
    /// <param name="cardId">The card to add to the instance.</param>
    /// <returns>If adding the card was successful.</returns>
    public bool AddTopDigivolutionCard(GameInstanceId gameInstanceId, GameCardId cardId);

    /// <summary>
    /// Adds a linked card to the instance.
    /// Returns false if maximum linked cards have been reached.
    /// </summary>
    /// <param name="instanceId">The instance to add the card to.</param>
    /// <param name="cardId">The card to add to the instance.</param>
    /// <returns>If adding the card to the links was successful.</returns>
    public bool AddLinkedCard(GameInstanceId instanceId, GameCardId cardId);
    
    /// <summary>
    /// Creates a new game instance with the specified top card.
    /// </summary>
    /// <param name="topCardId">The card to act as the card.</param>
    /// <returns>The instance that was created for the card.</returns>
    public GameInstance Create(GameCardId topCardId);

    /// <summary>
    /// Retrieves a single game instance by its ID.
    /// Returns null if not found.
    /// </summary>
    /// <param name="instanceId">The unique identifier of the instance.</param>
    /// <returns>The instance with the identifier.</returns>
    public GameInstance? Get(GameInstanceId instanceId);
    
    /// <summary>
    /// Retrieves all game instances currently stored in the repository.
    /// </summary>
    /// <returns>All instances that have been created during the game.</returns>
    public IEnumerable<GameInstance> GetAll();
    
    /// <summary>
    /// Retrieves the specific instance that a card is a part of.
    /// </summary>
    /// <param name="cardId">The card's unique identifier.</param>
    /// <returns>The game instance that card is a part of.</returns>
    public GameInstance? GetInstanceFromCard(GameCardId cardId);
    
    /// <summary>
    /// Retrieves the linked card IDs of the specified instance.
    /// </summary>
    /// <param name="instanceId">The instance to retrieve the linked cards from.</param>
    /// <returns>A list of cards linked to an instance.</returns>
    public IReadOnlyList<GameCardId>? GetLinkedCards(GameInstanceId instanceId);

    /// <summary>
    /// Gets the top card of a game instance.
    /// </summary>
    /// <param name="gameInstanceId">The game instance to get the top card for.</param>
    /// <returns>The top card of the game instance provided.</returns>
    public GameCardId? GetTopCard(GameInstanceId gameInstanceId);

    /// <summary>
    /// Retrieves multiple instances by their IDs.
    /// </summary>
    /// <param name="instanceIds">A collection of instance ids to retrieve the instances for.</param>
    /// <returns>All the instances with the particular identifiers.</returns>
    public IEnumerable<GameInstance> GetValues(params GameInstanceId[] instanceIds);
    
    /// <summary>
    /// Removes a game instance from the repository.
    /// Returns true if the instance was successfully removed.
    /// </summary>
    /// <param name="instanceId">The instance to remove from the game.</param>
    /// <returns>If removing the instance was successful.</returns>
    public bool Remove(GameInstanceId instanceId);
    
    /// <summary>
    /// Removes the top <paramref name="count"/> digivolution cards from the instance stack.
    /// </summary>
    /// <param name="instanceId">The instance to remove digivolution cards from.</param>
    /// <param name="count">The number of cards to remove from the digivolution cards.</param>
    /// <returns>A list of cards removed from the instance.</returns>
    public IReadOnlyList<GameCardId>? RemoveTopDigivolutionCards(GameInstanceId instanceId, int count);
    
    /// <summary>
    /// Removes the bottom <paramref name="count"/> digivolution cards from the instance stack.
    /// </summary>
    /// <param name="instanceId">The instance to remove digivolution cards from.</param>
    /// <param name="count">The number of cards to remove from the digivolution cards.</param>
    /// <returns>A list of cards removed from the instance.</returns>
    public IReadOnlyList<GameCardId>? RemoveBottomDigivolutionCards(GameInstanceId instanceId, int count);
    
    /// <summary>
    /// Removes a specific digivolution card from the instance stack.
    /// Returns true if the card was removed, false if not found, or null if instance does not exist.
    /// </summary>
    /// <param name="instanceId">The instance to remove digivolution cards from.</param>
    /// <param name="cardId">The specific card to remove from the digivolution stack.</param>
    /// <returns>If the card was removed from the instance's digivolution cards.</returns>
    public bool? RemoveDigivolutionCard(GameInstanceId instanceId, GameCardId cardId);
    
    /// <summary>
    /// Removes a specific linked card from the instance.
    /// Returns true if successful, false if the card is not linked, or null if the instance does not exist.
    /// </summary>
    /// <param name="instanceId">The instance to remove the linked card from.</param>
    /// <param name="cardId">The specific card to remove from the link stack.</param>
    /// <returns>If the card was removed from the instance's links.</returns>
    public bool? RemoveLinkedCard(GameInstanceId instanceId, GameCardId cardId);
    
    /// <summary>
    /// Removes the top card from the instance stack, keeping the rest intact.
    /// Returns true if successful.
    /// </summary>
    /// <param name="instanceId">The unique identifier of the instance to remove the top card from.</param>
    /// <returns>The card that was removed from the instance.</returns>
    public GameCardId? RemoveTopCard(GameInstanceId instanceId);

    /// <summary>
    /// Sets the suspended state of the specified instance.
    /// </summary>
    /// <param name="instanceId">The instance to change to suspended or unsuspended.</param>
    /// <param name="suspended">If the instance should become the suspended position.</param>
    /// <returns>If the instance's suspended state has changed.</returns>
    public bool SetSuspended(GameInstanceId instanceId, Position suspended);
    public IEnumerable<GameCardId>? GetDigivolutionCards(GameInstanceId instanceId);
    public IEnumerable<GameCardId>? GetAllCardsInInstance(GameInstanceId instanceId);
}
