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
    /// Gets the colour (or colours) an Option card needs the player to control to be Used, which is its Use Condition.
    /// </summary>
    /// <param name="gameCardId">The card to get the Option colour of.</param>
    /// <returns>The colour flags of the Option, or none for a card that is not an Option.</returns>
    public Colour GetOptionColour(GameCardId gameCardId);

    /// <summary>
    /// Gets the memory cost to play the card.
    /// </summary>
    /// <param name="gameCardId">The card to get the cost for.</param>
    /// <returns>The play cost, or null if the card cannot be played.</returns>
    public int? GetPlayCost(GameCardId gameCardId);

    /// <summary>
    /// Gets the set number the card is printed with, such as "ST1-03". Every physical copy of a card shares it, and a card script is found with it.
    /// </summary>
    /// <param name="gameCardId">The card to get the set number of.</param>
    /// <returns>The set number of the card.</returns>
    public string GetSetId(GameCardId gameCardId);

    /// <summary>
    /// Gets the traits of the card. Scripting hosts decide for themselves what to ask of the list (such as whether it holds a trait).
    /// </summary>
    /// <param name="gameCardId">The card to get the traits of.</param>
    /// <returns>The traits of the card.</returns>
    public IReadOnlyList<Trait> GetTraits(GameCardId gameCardId);

    /// <summary>
    /// Gets the memory cost to Use the card, as an Option.
    /// </summary>
    /// <param name="gameCardId">The card to get the cost for.</param>
    /// <returns>The Use cost, or null if the card has none (it is not an Option).</returns>
    public int? GetUseCost(GameCardId gameCardId);
}
