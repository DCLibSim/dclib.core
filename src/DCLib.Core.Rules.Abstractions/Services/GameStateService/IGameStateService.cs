namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Models;
using Types;

/// <summary>
/// Service for managing the game state, including player fields, card locations, and turn information.
/// </summary>
public interface IGameStateService
{
    /// <summary>
    /// Initializes the game state repository with the initial fields.
    /// </summary>
    public void InitializePlayerFields();
    
    /// <summary>
    /// Checks if a player can pay the memory cost.
    /// </summary>
    /// <param name="player">The player trying to pay the cost.</param>
    /// <param name="cost">The cost being paid.</param>
    /// <returns>If the player is allowed to pay the cost.</returns>
    public bool CanPayCost(Player player, int cost);
    
    /// <summary>
    /// Adds cards from the player's deck to the hand up to a certain amount.
    /// </summary>
    /// <param name="player">The player who will be drawing.</param>
    /// <param name="number">The number of cards to draw.</param>
    /// <returns>The number of cards that were drawn successfully.</returns>
    public int DrawCards(Player player, int number);

    /// <summary>
    /// A filtering expression to get cards that match certain criteria and are in certain locations on the field.
    /// </summary>
    /// <param name="filter">The filter to check the cards against.</param>
    /// <param name="referencePlayer">The player to check as <paramref name="locationSelf"/>.</param>
    /// <param name="locationSelf">The zones to check across the <paramref name="referencePlayer"/>'s field.</param>
    /// <param name="locationOpponent">The zones to check across the opponent's field.</param>
    /// <param name="exclude">Cards to ignore as part of retrieval.</param>
    /// <param name="filterArgs">Additional arguments to pass into the <paramref name="filter"/>.</param>
    /// <returns>A list of cards that fulfill the condition.</returns>
    public IEnumerable<GameCardId> GetMatchingCards(
        Func<GameCardId, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCardId>? exclude = null,
        params object?[] filterArgs
    );

    /// <summary>
    /// A filtering expression to get characters that match certain criteria and are in certain locations on the field.
    /// </summary>
    /// <param name="filter">The filter to check the cards against.</param>
    /// <param name="referencePlayer">The player to check as <paramref name="locationSelf"/>.</param>
    /// <param name="locationSelf">The zones to check across the <paramref name="referencePlayer"/>'s field.</param>
    /// <param name="locationOpponent">The zones to check across the opponent's field.</param>
    /// <param name="exclude">Characters to ignore as part of retrieval.</param>
    /// <param name="filterArgs">Additional arguments to pass into the <paramref name="filter"/>.</param>
    /// <returns>A list of cards that fulfill the condition.</returns>
    public IEnumerable<GameCharacterId> GetMatchingCharacters(
        Func<GameCharacterId, object?[], bool>? filter,
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        IEnumerable<GameCharacterId>? exclude = null,
        params object?[] filterArgs);

    /// <summary>
    /// Gets the memory value for a player.
    /// </summary>
    /// <param name="player">The player to check their memory for.</param>
    /// <returns>The effective memory value for the player (applying negatives for opponent memories).</returns>
    public int GetMemory(Player player);
    
    /// <summary>
    /// Shuffles a player's deck.
    /// </summary>
    /// <param name="player">The player whose deck to shuffle.</param>
    /// <returns>If the deck was successfully shuffled.</returns>
    public bool ShuffleDeck(Player player);
    
    /// <summary>
    /// Gets the player whose turn it currently is.
    /// </summary>
    /// <returns></returns>
    public Player GetTurnPlayer();
    
    /// <summary>
    /// Gets the current turn phase and step within the phase.
    /// </summary>
    /// <returns></returns>
    public (TurnPhase phase, int phaseStep) GetTurnPhase();

    /// <summary>
    /// Makes the specified player pay a memory cost.
    /// </summary>
    /// <param name="player">The player that is paying the cost.</param>
    /// <param name="cost">The cost that player needs to pay.</param>
    /// <returns>If the cost was successfully paid.</returns>
    public bool PayCost(Player player, int cost);

    /// <summary>
    /// Sets the global memory value from the context of a player.
    /// </summary>
    /// <param name="player">The player whose context we use for modifying the memory value.</param>
    /// <param name="newMemory">The new memory value for everyone.</param>
    /// <returns>If the memory was successfully changed.</returns>
    public bool SetMemory(Player player, int newMemory);
}