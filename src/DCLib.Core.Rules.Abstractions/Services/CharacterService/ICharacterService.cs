namespace DCLib.Core.Rules.Abstractions.Services.CharacterService;

using Models;
using Types;

/// <summary>
/// The public API for making actions and getting information about characters.
/// </summary>
public partial interface ICharacterService
{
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
    /// Links a card to a character: the card becomes one of the character's linked cards.
    /// </summary>
    /// <remarks>
    /// This is only the move. It does not pay a cost or check the link requirement, and it does not raise <see cref="TriggerEvent.Linked"/>:
    /// a Procedure ability that calls it from its operation has the engine raise its trigger event once the operation reports success.
    /// Linked cards over the character's maximum are trashed by the next rules check.
    /// </remarks>
    /// <param name="characterId">The character that receives the link.</param>
    /// <param name="cardId">The card to link.</param>
    /// <returns>True if the card was linked. False if the character cannot have links, or the move was not allowed (for example, a token).</returns>
    public bool AddAsLinkedCard(GameCharacterId characterId, GameCardId cardId);

    /// <summary>
    /// Places a card among a character's digivolution cards, which is what a DNA Digivolution material that is not itself a character becomes.
    /// </summary>
    /// <remarks>
    /// This is only the move, and the card can come from anywhere, such as the hand. It does not pay a cost, check a requirement, or raise an event.
    /// </remarks>
    /// <param name="characterId">The character that receives the card.</param>
    /// <param name="cardId">The card to place.</param>
    /// <param name="index">Where in the digivolution cards the card goes, as in <see cref="FieldIndex"/>. By default, the bottom.</param>
    /// <returns>True if the card was added. False if the move was not allowed (for example, either card is a token).</returns>
    public bool AddToDigivolutionCard(GameCharacterId characterId, GameCardId cardId, int index = FieldIndex.Last);

    /// <summary>
    /// Whether the character can declare an attack at all, whatever the target.
    /// </summary>
    /// <param name="characterId">The character that would attack.</param>
    /// <returns>False while another attack is underway, or if the character cannot attack or cannot suspend to do so.</returns>
    public bool CanDeclareAttack(GameCharacterId characterId);

    /// <summary>
    /// Whether the character can declare an attack on the opposing player now.
    /// </summary>
    /// <param name="characterId">The character that would attack.</param>
    /// <returns>False if it cannot declare an attack, or an effect stops it from attacking the player.</returns>
    public bool CanAttackPlayer(GameCharacterId characterId);

    /// <summary>
    /// Whether the character can declare an attack on the target now, under the normal attack rules and applied effects.
    /// </summary>
    /// <param name="characterId">The character that would attack.</param>
    /// <param name="targetId">The character that would be attacked.</param>
    /// <returns>False if the attack is not allowed. An unsuspended target is only allowed when an effect permits it.</returns>
    public bool CanAttackTarget(GameCharacterId characterId, GameCharacterId targetId);

    /// <summary>
    /// Gets the controller of the player.
    /// </summary>
    /// <param name="characterId">The character we are getting the controller for.</param>
    /// <returns>The player controlling the character.</returns>
    public Player GetController(GameCharacterId characterId);

    /// <summary>
    /// Gets whether a character is a Digimon, as the rules see it: the card on top of its stack is a Digimon (or a Digi-Egg), or an effect makes it one.
    /// </summary>
    /// <param name="characterId">The character to check.</param>
    /// <returns>If the character is a Digimon.</returns>
    public bool IsDigimon(GameCharacterId characterId);

    /// <summary>
    /// Checks whether a character is in the given location. <see cref="Location"/> is a flags enum, so a combined value can be passed.
    /// </summary>
    /// <remarks>A deleted character is kept in limbo until the next open game state, so it is no longer in the battle area.</remarks>
    /// <param name="characterId">The character to check.</param>
    /// <param name="location">The location (or combination of locations) to check against.</param>
    /// <returns>True if the character is in any of the locations.</returns>
    public bool IsLocation(GameCharacterId characterId, Location location);

    /// <summary>
    /// Whether the character is suspended.
    /// </summary>
    /// <param name="characterId">The character to check.</param>
    /// <returns>If the character is suspended.</returns>
    public bool IsSuspended(GameCharacterId characterId);

    /// <summary>
    /// Gets whether a character is a Tamer, as the rules see it (the card on top of its stack is a Tamer).
    /// </summary>
    /// <param name="characterId">The character to check.</param>
    /// <returns>If the character is a Tamer.</returns>
    public bool IsTamer(GameCharacterId characterId);
    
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
    /// Creates a new character from a card and places it on the field, as the first step of DNA Digivolution.
    /// </summary>
    /// <remarks>
    /// This is only the creation. It does not pay a cost, check a requirement, or raise <see cref="TriggerEvent.Played"/>, which the
    /// play action raises. The new character is Unsuspended.
    /// </remarks>
    /// <param name="cardId">The card that becomes the new character's top card.</param>
    /// <param name="player">The player whose field the character is created on.</param>
    /// <param name="location">The location to create the character in, such as the Battle Area.</param>
    /// <returns>The new character, or null if it could not be created.</returns>
    public GameCharacterId? CreateCharacter(GameCardId cardId, Player player, Location location);

    /// <summary>
    /// Merges <paramref name="otherId"/> into <paramref name="intoId"/>, as one step of DNA Digivolution: the other character leaves the
    /// field and its stack goes under the first character's cards.
    /// </summary>
    /// <remarks>
    /// The other character leaving is subject to effects that stop characters leaving the field and to interrupting abilities.
    /// It does not pay a cost, check a requirement, or raise an event, and it does not change whether the character is suspended.
    /// </remarks>
    /// <param name="intoId">The character that the other one merges into.</param>
    /// <param name="otherId">The character that leaves the field.</param>
    /// <param name="cancellationToken">Cancels the interrupt prompts.</param>
    /// <returns>True if merged. False, with nothing changed, if the characters are the same, either has a token, or the other character could not leave the field.</returns>
    public Task<bool> MergeCharacters(GameCharacterId intoId, GameCharacterId otherId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Links one character to another: the other character leaves the field, its digivolution cards and link cards are trashed, and its
    /// top card becomes a link card. <see cref="AddAsLinkedCard"/> is the equivalent for a card that is not on the field.
    /// </summary>
    /// <param name="characterId">The character that receives the link.</param>
    /// <param name="otherCharacterId">The character to link to it.</param>
    /// <param name="cancellationToken">Cancels the interrupt prompts.</param>
    /// <returns><c>true</c> if it was linked.</returns>
    public Task<bool> LinkCharacterToCharacter(
        GameCharacterId characterId,
        GameCharacterId otherCharacterId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The cards linked to a character.
    /// </summary>
    public IReadOnlyList<GameCardId> GetLinkedCards(GameCharacterId characterId);

    /// <summary>
    /// How many cards can be linked to a character, including effects that change it. Zero for a character that is not a Digimon.
    /// </summary>
    public int GetMaximumLinks(GameCharacterId characterId);

    /// <summary>
    /// Whether a character has left the field.
    /// </summary>
    public bool IsRemoved(GameCharacterId characterId);
}
