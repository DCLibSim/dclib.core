namespace DCLib.Core.Repositories.GameInstanceRepository;

using Game.Models;
using System.Collections.Generic;

/// <summary>
/// Repository interface for managing <see cref="GameInstance"/> objects on the field.
/// Handles creation, removal, digivolution, top card manipulation, linked cards, and suspension state.
/// </summary>
internal interface IGameInstanceRepository
{
    /// <summary>
    /// Adds a new top card to the specified instance, moving the current top card to the stack.
    /// </summary>
    public bool AddTopCard(GameInstanceId gameInstanceId, GameCardId newTop);
    
    /// <summary>
    /// Adds a linked card to the instance.
    /// Returns false if maximum linked cards have been reached.
    /// </summary>
    public bool AddLinkedCard(GameInstanceId instanceId, GameCardId cardId);
    
    /// <summary>
    /// Creates a new game instance with the specified top card.
    /// </summary>
    public GameInstance Create(GameCardId topCardId);

    /// <summary>
    /// Retrieves a single game instance by its ID.
    /// Returns null if not found.
    /// </summary>
    /// <param name="instanceId">The unique identifier of the instance.</param>
    public GameInstance? Get(GameInstanceId instanceId);
    
    /// <summary>
    /// Retrieves all game instances currently stored in the repository.
    /// </summary>
    public IEnumerable<GameInstance> GetAll();
    
    /// <summary>
    /// Retrieves the specific instance that a card is a part of.
    /// </summary>
    /// <param name="cardId">The card's unqiue identifier.</param>
    /// <returns>The game instance that card is a part of.</returns>
    public GameInstance? GetInstanceFromCard(GameCardId cardId);
    
    /// <summary>
    /// Retrieves the linked card IDs of the specified instance.
    /// </summary>
    public IReadOnlyList<GameCardId>? GetLinkedCards(GameInstanceId instanceId);
    
    /// <summary>
    /// Retrieves multiple instances by their IDs.
    /// </summary>
    public IEnumerable<GameInstance> GetValues(params GameInstanceId[] instanceIds);
    
    /// <summary>
    /// Removes a game instance from the repository.
    /// Returns true if the instance was successfully removed.
    /// </summary>
    public bool Remove(GameInstanceId instanceId);
    
    /// <summary>
    /// Removes the top <paramref name="count"/> digivolution cards from the instance stack.
    /// </summary>
    public IReadOnlyList<GameCardId>? RemoveTopDigivolutionCards(GameInstanceId instanceId, int count);
    
    /// <summary>
    /// Removes the bottom <paramref name="count"/> digivolution cards from the instance stack.
    /// </summary>
    public IReadOnlyList<GameCardId>? RemoveBottomDigivolutionCards(GameInstanceId instanceId, int count);
    
    /// <summary>
    /// Removes a specific digivolution card from the instance stack.
    /// Returns true if the card was removed, false if not found, or null if instance does not exist.
    /// </summary>
    public bool? RemoveDigivolutionCard(GameInstanceId instanceId, GameCardId cardId);
    
    /// <summary>
    /// Removes a specific linked card from the instance.
    /// Returns true if successful, false if the card is not linked, or null if the instance does not exist.
    /// </summary>
    public bool? RemoveLinkedCard(GameInstanceId instanceId, GameCardId cardId);
    
    /// <summary>
    /// Removes the top card from the instance stack, keeping the rest intact.
    /// Returns true if successful.
    /// </summary>
    /// <returns>The card that was removed from the instance.</returns>
    public GameCardId? RemoveTopCard(GameInstanceId instanceId);
    
    /// <summary>
    /// Sets the suspended state of the specified instance.
    /// </summary>
    public bool SetSuspended(GameInstanceId instanceId, bool suspended);

    bool AddBottomDigivolutionCard(GameInstanceId gameInstanceId, GameCardId cardId);
    bool AddTopDigivolutionCard(GameInstanceId gameInstanceId, GameCardId cardId);
}
