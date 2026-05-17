namespace DCLib.Core.Rules.Abstractions.Services.CardService;

using Models;
using Types;

/// <summary>
/// Provides services for querying card states and properties in the game.
/// </summary>
public interface ICardService
{
    /// <summary>
    /// Checks if the specified card can be digivolved into, does not have an effect that prevents digivolution.
    /// </summary>
    /// <param name="gameCardId">The ID of the card to check.</param>
    /// <returns>True if the card does not have an effect that prevents digivolution.</returns>
    public bool CardIsDigivolveable(GameCardId gameCardId);
    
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
    /// <param name="gameCardId">The ID of the card.</param>
    /// <returns></returns>
    public string? GetCardSetId(GameCardId gameCardId);

    /// <summary>
    /// Gets all continuous abilities with the specified applied effect.
    /// </summary>
    /// <param name="gameCardId">The ID of the card.</param>
    /// <param name="appliedEffect">The applied effect to filter on.</param>
    /// <returns>A list of abilities registered to that card that fulfil the condition(s).</returns>
    public IList<AbilityId> GetContinuousAbilitiesWithAppliedEffect(GameCardId gameCardId, AppliedEffect appliedEffect);
    
    /// <summary>
    /// Gets the current controller of the specified card.
    /// </summary>
    /// <param name="gameCardId">The ID of the card.</param>
    /// <returns>The player that currently controls the card.</returns>
    public Player GetController(GameCardId gameCardId);

    /// <summary>
    /// Gets all the digivolution conditions for the specified card.
    /// </summary>
    /// <param name="gameCardId">The ID of the card.</param>
    /// <returns>A list of ability ids that represent digivolution conditions.</returns>
    public IList<AbilityId> GetDigivolutionConditions(GameCardId gameCardId);
}