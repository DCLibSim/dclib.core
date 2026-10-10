namespace DCLib.Core.Rules.QueryServices.Cards;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.StateServices;
using StateServices.AppliedEffect;

/// <summary>
/// A service for querying information about a character.
/// It uses information from a <see cref="IAppliedEffectService"/> in order to get information.
/// </summary>
internal interface IQueryCardService
{
    /// <summary>
    /// Checks if a card can be played.
    /// </summary>
    /// <param name="card">The card that is being played.</param>
    /// <returns>If the card can be played.</returns>
    public bool CardIsPlayable(GameCard card);
    
    /// <summary>
    /// Gets the card from the repository by the card's identifier.
    /// </summary>
    /// <param name="gameCardId">The card identifier to retrieve the card for.</param>
    /// <returns>The card registered to the identifier.</returns>
    public GameCard GetCardById(GameCardId gameCardId);
    
    /// <summary>
    /// Gets the memory cost value of a card.
    /// </summary>
    /// <param name="card"></param>
    /// <returns></returns>
    public int? GetCardPlayCost(GameCard card);
    
    /// <summary>
    /// Gets the index storing the card name for a card.
    /// </summary>
    /// <param name="card">The card we need to retrieve the card name storage for.</param>
    /// <returns>The index of the card name.</returns>
    public int? GetCardName(GameCard card);
    
    /// <summary>
    /// Gets the card's set identifier.
    /// </summary>
    /// <param name="card">The card we need to retrieve the set identifier for.</param>
    /// <returns>The set identifier of the card.</returns>
    public string? GetCardSetId(GameCard card);
    
    /// <summary>
    /// Gets the controller of the card currently.
    /// </summary>
    /// <param name="card">The card we need to retrieve the controller for.</param>
    /// <returns>The player that controls the card.</returns>
    public Player GetController(GameCard card);
}
