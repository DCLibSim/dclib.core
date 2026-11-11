namespace DCLib.Core.Rules.Abstractions.Services.CardService;

using Models;

/// <summary>
/// The public API for getting information about cards.
/// </summary>
public partial interface ICardService
{
    /// <summary>
    /// Gets the names of the card with the given game card ID.
    /// </summary>
    /// <param name="gameCardId">The card to retrieve the name identifiers for.</param>
    /// <returns>A list of name identifiers assigned to the card.</returns>
    public int[] GetNames(GameCardId gameCardId);
}
