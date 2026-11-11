namespace DCLib.Core.Rules.Abstractions.Services.CharacterService;

using Models;
using Types;

/// <summary>
/// The public API for making actions and getting information about characters.
/// </summary>
public partial interface ICharacterService
{
    /// <summary>
    /// Gets the controller of the player.
    /// </summary>
    /// <param name="characterId">The character we are getting the controller for.</param>
    /// <returns>The player controlling the character.</returns>
    public Player GetController(GameCharacterId characterId);

    /// <summary>
    /// Checks whether a character is in the given location. <see cref="Location"/> is a flags enum, so a combined value can be passed.
    /// </summary>
    /// <remarks>A deleted character is kept in limbo until the next open game state, so it is no longer in the battle area.</remarks>
    /// <param name="characterId">The character to check.</param>
    /// <param name="location">The location (or combination of locations) to check against.</param>
    /// <returns>True if the character is in any of the locations.</returns>
    public bool IsLocation(GameCharacterId characterId, Location location);

    /// <summary>
    /// Gets the top card of a character.
    /// </summary>
    /// <param name="characterId">The character to get the top card of.</param>
    /// <returns>The card currently on top of the character's stack.</returns>
    public GameCardId GetTopCard(GameCharacterId characterId);

    /// <summary>
    /// Gets the digivolution cards under a character's top card.
    /// </summary>
    /// <param name="characterId">The character to get the digivolution cards of.</param>
    /// <returns>The digivolution cards, top-most first.</returns>
    public IReadOnlyList<GameCardId> GetDigivolutionCards(GameCharacterId characterId);
}