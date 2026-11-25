namespace DCLib.Core.Rules.BaseQueryServices.Field;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Query service for finding and counting cards and characters across the fields of a
/// player and their opponent. Read-only: it never mutates game state.
/// </summary>
internal interface IQueryFieldService
{
    /// <summary>
    /// Gets a list of cards from a character that fulfill a certain criteria.
    /// </summary>
    /// <param name="gameCharacterId">The character to get the cards from.</param>
    /// <param name="stackLocation">
    /// The location of the cards in the character. Typically <see cref="Location.DigivolutionCard"/>, <see cref="Location.LinkedCard"/>,
    /// or <see cref="Location.TopCard"/>.
    /// </param>
    /// <param name="filter">A filter that the card(s) should meet. If <c>null</c>, no filtering is applied.</param>
    /// <param name="exclude">A list of cards that we should exclude from the selection.</param>
    /// <returns>A list of cards that fulfill the criteria from a character's stack.</returns>
    public IEnumerable<GameCard> GetCardsFromStack(
        GameCharacterId gameCharacterId,
        Location stackLocation,
        Func<GameCard, bool>? filter = null,
        IEnumerable<GameCardId>? exclude = null);

    /// <summary>
    /// Gets the number of cards matching a certain criteria from a player(s)' fields.
    /// </summary>
    /// <param name="referencePlayer">The player who we check <paramref name="locationSelf"/> against.</param>
    /// <param name="locationSelf">The <paramref name="referencePlayer"/>'s location to find cards against.</param>
    /// <param name="locationOpponent">The opponent of <paramref name="referencePlayer"/> to find cards against.</param>
    /// <param name="filter">A filter that the card(s) should meet. If <c>null</c>, no filtering is applied.</param>
    /// <param name="exclude">A list of cards that we should exclude from the selection.</param>
    /// <returns>The number of cards that fulfill the criteria across the specified locations.</returns>
    public int GetLocationCardCount(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCard, bool>? filter = null,
        IEnumerable<GameCardId>? exclude = null);

    /// <summary>
    /// Gets the number of characters matching a certain criteria from a player(s)' fields.
    /// </summary>
    /// <param name="referencePlayer">The player who we check <paramref name="locationSelf"/> against.</param>
    /// <param name="locationSelf">The <paramref name="referencePlayer"/>'s location to find characters against.</param>
    /// <param name="locationOpponent">The opponent of <paramref name="referencePlayer"/> to find characters against.</param>
    /// <param name="filter">A filter that the character(s) should meet. If <c>null</c>, no filtering is applied.</param>
    /// <param name="exclude">A list of characters that we should exclude from the selection.</param>
    /// <returns>The number of characters that fulfill the criteria across the specified locations.</returns>
    public int GetLocationCharacterCount(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCharacter, bool>? filter = null,
        IEnumerable<GameCharacterId>? exclude = null);

    /// <summary>
    /// Gets the cards matching a certain criteria from a player(s)' fields.
    /// </summary>
    /// <param name="referencePlayer">The player who we check <paramref name="locationSelf"/> against.</param>
    /// <param name="locationSelf">The <paramref name="referencePlayer"/>'s location to find cards against.</param>
    /// <param name="locationOpponent">The opponent of <paramref name="referencePlayer"/> to find cards against.</param>
    /// <param name="filter">A filter that the card(s) should meet. If <c>null</c>, no filtering is applied.</param>
    /// <param name="exclude">A list of cards that we should exclude from the selection.</param>
    /// <returns>The cards that fulfill the criteria across the specified locations.</returns>
    public IEnumerable<GameCard> GetMatchingCards(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCard, bool>? filter = null,
        IEnumerable<GameCardId>? exclude = null
    );

    /// <summary>
    /// Gets cards matching the specified locations, including cards that are currently revealed.
    /// This query is intended for resolving Applied Effects; revealed cards remain excluded from ordinary queries.
    /// </summary>
    /// <param name="referencePlayer">The player who <paramref name="locationSelf"/> is relative to.</param>
    /// <param name="locationSelf">The reference player's locations to search.</param>
    /// <param name="locationOpponent">The opponent's locations to search.</param>
    /// <param name="filter">An optional predicate to apply to matching cards.</param>
    /// <param name="exclude">Cards to exclude from the results.</param>
    /// <returns>Matching cards, including revealed cards that remain in the specified locations.</returns>
    public IEnumerable<GameCard> GetMatchingCardsForAppliedEffects(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCard, bool>? filter = null,
        IEnumerable<GameCardId>? exclude = null);

    /// <summary>
    /// Gets the characters matching a certain criteria from a player(s)' fields.
    /// </summary>
    /// <param name="referencePlayer">The player who we check <paramref name="locationSelf"/> against.</param>
    /// <param name="locationSelf">The <paramref name="referencePlayer"/>'s location to find characters against.</param>
    /// <param name="locationOpponent">The opponent of <paramref name="referencePlayer"/> to find characters against.</param>
    /// <param name="filter">A filter that the character(s) should meet. If <c>null</c>, no filtering is applied.</param>
    /// <param name="exclude">A list of characters that we should exclude from the selection.</param>
    /// <returns>The characters that fulfill the criteria across the specified locations.</returns>
    public IEnumerable<GameCharacter> GetMatchingCharacters(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCharacter, bool>? filter = null,
        IEnumerable<GameCharacterId>? exclude = null);

    /// <summary>
    /// Determines whether at least <paramref name="minimumCount"/> cards matching a certain criteria
    /// exist in a player(s)' fields.
    /// </summary>
    /// <param name="referencePlayer">The player who we check <paramref name="locationSelf"/> against.</param>
    /// <param name="locationSelf">The <paramref name="referencePlayer"/>'s location to find cards against.</param>
    /// <param name="locationOpponent">The opponent of <paramref name="referencePlayer"/> to find cards against.</param>
    /// <param name="filter">A filter that the card(s) should meet. If <c>null</c>, no filtering is applied.</param>
    /// <param name="minimumCount">The minimum number of matching cards required. Defaults to 1.</param>
    /// <param name="exclude">A list of cards that we should exclude from the selection.</param>
    /// <returns>
    /// <c>true</c> if the number of matching cards is greater than or equal to <paramref name="minimumCount"/>;
    /// otherwise <c>false</c>.
    /// </returns>
    public bool IsExistingCards(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCard, bool>? filter = null,
        int minimumCount = 1,
        IEnumerable<GameCardId>? exclude = null);

    /// <summary>
    /// Determines whether at least <paramref name="minimumCount"/> characters matching a certain criteria
    /// exist in a player(s)' fields.
    /// </summary>
    /// <param name="referencePlayer">The player who we check <paramref name="locationSelf"/> against.</param>
    /// <param name="locationSelf">The <paramref name="referencePlayer"/>'s location to find characters against.</param>
    /// <param name="locationOpponent">The opponent of <paramref name="referencePlayer"/> to find characters against.</param>
    /// <param name="filter">A filter that the character(s) should meet. If <c>null</c>, no filtering is applied.</param>
    /// <param name="minimumCount">The minimum number of matching characters required. Defaults to 1.</param>
    /// <param name="exclude">A list of characters that we should exclude from the selection.</param>
    /// <returns>
    /// <c>true</c> if the number of matching characters is greater than or equal to <paramref name="minimumCount"/>;
    /// otherwise <c>false</c>.
    /// </returns>
    public bool IsExistingCharacter(
        Player referencePlayer,
        Location locationSelf,
        Location locationOpponent,
        Func<GameCharacter, bool>? filter = null,
        int minimumCount = 1,
        IEnumerable<GameCharacterId>? exclude = null);
}