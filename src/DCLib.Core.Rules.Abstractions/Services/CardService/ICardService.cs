namespace DCLib.Core.Rules.Abstractions.Services.CardService;

using Models;

/// <summary>
/// Provides services for querying card states and properties in the game.
/// </summary>
public interface ICardService
{
    /// <summary>
    /// Checks if the specified card can be played in the current game state.
    /// </summary>
    /// <param name="gameCardId">The ID of the card to check.</param>
    /// <returns>True if the card is playable, false otherwise.</returns>
    public bool CardIsPlayable(GameCardId gameCardId);

    /// <summary>
    /// Retrieves the name identifier of the specified card.
    /// </summary>
    /// <param name="gameCardId">The ID of the card.</param>
    /// <returns>The card name as an integer, or null if not found.</returns>
    public int? GetCardName(GameCardId gameCardId);
    
    /// <summary>
    /// Retrieves the set number identifier of the specified card.
    /// </summary>
    /// <param name="gameCardId"></param>
    /// <returns></returns>
    public string? GetCardSetId(GameCardId gameCardId);
}