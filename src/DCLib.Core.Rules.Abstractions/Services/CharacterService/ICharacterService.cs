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

    /// <summary>
    /// Digivolves a character: the card becomes the character's new top card, and the previous top card becomes its top digivolution card.
    /// </summary>
    /// <remarks>
    /// This is only the move. It does not pay a cost or check any requirement, and it does not raise <see cref="TriggerEvent.Digivolved"/>:
    /// a Procedure ability that calls it from its operation has the engine raise its trigger event once the operation reports success.
    /// </remarks>
    /// <param name="characterId">The character that digivolves.</param>
    /// <param name="cardId">The card to place on top of the character.</param>
    /// <returns>True if the card was added. False if the move was not allowed (for example, either card is a token).</returns>
    public bool AddAsTopCard(GameCharacterId characterId, GameCardId cardId);

    /// <summary>
    /// Merges <paramref name="otherId"/> into <paramref name="intoId"/>, as in DNA Digivolution: the other character stops existing and its
    /// stack goes under the survivor's, after the survivor's own cards. The survivor is Unsuspended.
    /// </summary>
    /// <remarks>
    /// This is only the move. It does not pay a cost, check a requirement, or raise <see cref="TriggerEvent.Digivolved"/>.
    /// Call <see cref="AddAsTopCard"/> first to place the digivolution card on top.
    /// </remarks>
    /// <param name="intoId">The character that survives.</param>
    /// <param name="otherId">The character that is merged into it.</param>
    /// <returns>True if merged. False, with nothing changed, if the characters are the same or either has a token.</returns>
    public bool MergeCharacters(GameCharacterId intoId, GameCharacterId otherId);
}
