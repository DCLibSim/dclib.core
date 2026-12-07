namespace DCLib.Core.Rules.GameHandlers;

using DCLib.Core.Data;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// The game handler contract for puzzles and tests.
/// Runs the shared game loop from <see cref="IBaseGameHandler"/> and additionally exposes the setup methods
/// that create cards and characters directly, which must not exist on handlers used for real games.
/// </summary>
public interface IPuzzleHandler : IBaseGameHandler
{
    /// <summary>
    /// Initializes the duel puzzle by setting up empty player fields.
    /// </summary>
    public void InitializeDuelPuzzle();

    /// <summary>
    /// Creates a card in a specific location on the field.
    /// </summary>
    /// <param name="player">The player to get the card.</param>
    /// <param name="card">The card to add.</param>
    /// <param name="location">The location to add the card to.</param>
    /// <returns>The identifier of the created card.</returns>
    public GameCardId AddCardToLocation(Player player, Card card, Location location);

    /// <summary>
    /// Creates a card underneath the character as a top card, digivolution card or linked card.
    /// </summary>
    /// <param name="card">The card to create.</param>
    /// <param name="characterId">The character to add it to.</param>
    /// <param name="location">The location the card should be in.</param>
    /// <returns>The identifier of the created card.</returns>
    public GameCardId AddCardToCharacter(Card card, GameCharacterId characterId, Location location);
    
    /// <summary>
    /// Creates a new character and card on the field, automatically attaching the card as the top card.
    /// </summary>
    /// <param name="player">The player to get the card.</param>
    /// <param name="topCard">The card data of the card to add as the top card.</param>
    /// <param name="location">The location of the character.</param>
    /// <returns></returns>
    public (GameCharacterId characterId, GameCardId cardId) AddCharacterOnField(Player player, Card topCard, Location location);

    /// <summary>
    /// Creates a character on the field from an existing card.
    /// </summary>
    /// <param name="player">The player creating the character.</param>
    /// <param name="topCard">The top card of the character.</param>
    /// <param name="location">The location to create the character at.</param>
    /// <returns>The identifier of the created character.</returns>
    public GameCharacterId CreateCharacterOnField(Player player, GameCardId topCard, Location location);
}
