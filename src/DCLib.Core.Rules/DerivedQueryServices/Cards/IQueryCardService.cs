namespace DCLib.Core.Rules.DerivedQueryServices.Cards;

using Data.Types;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// A service for querying information about a character.
/// It uses information from a <see cref="IAppliedEffectService"/> in order to get information.
/// </summary>
internal interface IQueryCardService
{
    /// <summary>
    /// Gets whether the card can be played at all, which is whether it has a play cost.
    /// </summary>
    /// <param name="gameCard">The card to check.</param>
    /// <returns>If the card has a play cost.</returns>
    /// <remarks>
    /// This does not check that the player can pay for it. A cost that is too high can still be reduced by interrupts as the card is played,
    /// so whether the player can play cards is a different check from whether a card is playable.
    /// </remarks>
    public bool CardIsPlayable(GameCard gameCard);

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
    public int[] GetCardNames(GameCard card);
    
    /// <summary>
    /// Gets the card's set identifier.
    /// </summary>
    /// <param name="card">The card we need to retrieve the set identifier for.</param>
    /// <returns>The set identifier of the card.</returns>
    public string? GetCardSetId(GameCard card);

    /// <summary>
    /// Gets the card's Option Use Cost.
    /// </summary>
    /// <param name="gameCard">The card to get the use cost.</param>
    /// <returns>The use cost of the card.</returns>
    public int? GetCardUseCost(GameCard gameCard);
    
    /// <summary>
    /// The colour(s) of the card.
    /// </summary>
    /// <param name="gameCard">The card to get the colours from.</param>
    /// <returns>The colours of the card.</returns>
    public Colour GetColour(GameCard gameCard);
    
    /// <summary>
    /// Gets the controller of the card currently.
    /// </summary>
    /// <param name="card">The card we need to retrieve the controller for.</param>
    /// <returns>The player that controls the card.</returns>
    public Player GetController(GameCard card);
}
