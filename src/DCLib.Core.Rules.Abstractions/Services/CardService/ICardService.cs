namespace DCLib.Core.Rules.Abstractions.Services.CardService;

using Data;
using Models;
using Types;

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
    /// Gets all continuous abilities that are currently applying a specific effect on a card.
    /// </summary>
    /// <param name="gameCardId">The ID of the card.</param>
    /// <param name="appliedEffect">The applied effect to filter on.</param>
    /// <param name="reasonModifier">A reason modifier to filter the continuous abilities on.</param>
    /// <returns>A list of abilities registered to that card that fulfil the condition(s).</returns>
    public IList<AbilityId> GetContinuousAbilitiesWithAppliedEffect(GameCardId gameCardId, AppliedEffect appliedEffect, Reason reasonModifier = Reason.None);

    /// <summary>
    /// Creates a card separately from the initilisation.
    /// </summary>
    /// <param name="player">The player to create the card for.</param>
    /// <param name="card">The card data to use for creation.</param>
    /// <param name="location">Where to put the card.</param>
    /// <returns>The card's field identifier for the purpose of the game.</returns>
    public GameCardId CreateToken(Player player, Card card, Location location);
    
    /// <summary>
    /// Gets the memory cost of a card.
    /// </summary>
    /// <param name="gameCardId">The card's identifier to check the memory cost of.</param>
    /// <returns>The memory cost of the card.</returns>
    public int GetCardMemoryCost(GameCardId gameCardId);

    /// <summary>
    /// Retrieves the name identifier of the specified card.
    /// </summary>
    /// <param name="gameCardId">The ID of the card.</param>
    /// <returns>The card name as an integer, or null if not found.</returns>
    public int? GetCardName(GameCardId gameCardId);
    
    /// <summary>
    /// Retrieves the set number identifier of the specified card.
    /// </summary>
    /// <param name="gameCardId">The ID of the card.</param>
    /// <returns></returns>
    public string? GetCardSetId(GameCardId gameCardId);

    /// <summary>
    /// Gets the current controller of the specified card.
    /// </summary>
    /// <param name="gameCardId">The ID of the card.</param>
    /// <returns>The player that currently controls the card.</returns>
    public Player GetController(GameCardId gameCardId);
}