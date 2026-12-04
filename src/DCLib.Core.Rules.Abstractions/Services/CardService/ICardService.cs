namespace DCLib.Core.Rules.Abstractions.Services.CardService;

using Data.Types;
using Models;
using Types;

/// <summary>
/// The public API for getting information about cards.
/// </summary>
public partial interface ICardService
{
    /// <summary>
    /// Gets the colour (or colours) printed on the card.
    /// </summary>
    /// <param name="gameCardId">The card to get the colour of.</param>
    /// <returns>The colour flags of the card.</returns>
    public Colour GetColour(GameCardId gameCardId);

    /// <summary>
    /// Gets the player that controls the card.
    /// </summary>
    /// <param name="gameCardId">The card to get the controller of.</param>
    /// <returns>The controlling player.</returns>
    public Player GetController(GameCardId gameCardId);

    /// <summary>
    /// Gets the DP printed on the card.
    /// </summary>
    /// <param name="gameCardId">The card to get the DP of.</param>
    /// <returns>The printed DP, or -1 if the card has none.</returns>
    public int GetDp(GameCardId gameCardId);

    /// <summary>
    /// Gets the level printed on the card.
    /// </summary>
    /// <param name="gameCardId">The card to get the level of.</param>
    /// <returns>The level, or null if the card has none.</returns>
    public int? GetLevel(GameCardId gameCardId);

    /// <summary>
    /// Gets the names of the card with the given game card ID.
    /// </summary>
    /// <param name="gameCardId">The card to retrieve the name identifiers for.</param>
    /// <returns>A list of name identifiers assigned to the card.</returns>
    public int[] GetNames(GameCardId gameCardId);

    /// <summary>
    /// Gets the memory cost to play the card.
    /// </summary>
    /// <param name="gameCardId">The card to get the cost for.</param>
    /// <returns>The play cost, or null if the card cannot be played.</returns>
    public int? GetPlayCost(GameCardId gameCardId);

    /// <summary>
    /// Gets the traits of the card. Scripting hosts decide for themselves what to ask of the list (such as whether it holds a trait).
    /// </summary>
    /// <param name="gameCardId">The card to get the traits of.</param>
    /// <returns>The traits of the card.</returns>
    public IReadOnlyList<Trait> GetTraits(GameCardId gameCardId);
}
