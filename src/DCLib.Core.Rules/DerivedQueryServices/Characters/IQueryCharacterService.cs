namespace DCLib.Core.Rules.DerivedQueryServices.Characters;

using Data.Types;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// A service for querying information about a character.
/// It uses information from a <see cref="IAppliedEffectService"/> in order to get information,
/// so returned values are the effective values after continuous effects, not the printed ones.
/// </summary>
internal interface IQueryCharacterService
{
    /// <summary>
    /// Gets the card type(s) of a character, including types added by applied effects.
    /// </summary>
    public CardTypes GetCardTypes(GameCharacter character);
    
    /// <summary>
    /// Gets the character from the repository by the character's identifier.
    /// </summary>
    /// <param name="characterId">The character identifier to retrieve the character for.</param>
    /// <returns>The character registered to the identifier.</returns>
    public GameCharacter GetCharacter(GameCharacterId characterId);

    /// <summary>
    /// Finds the character whose card stack contains the given card.
    /// </summary>
    /// <param name="gameCardId">The identifier of the card to look for in character stacks.</param>
    /// <returns>The character whose stack contains the card, or <c>null</c> if no character has it.</returns>
    public GameCharacter? GetCharacterWithCardInStack(GameCardId gameCardId);
    
    /// <summary>
    /// Gets the colour(s) of a character.
    /// </summary>
    /// <param name="character">The character we need to retrieve the colour for.</param>
    /// <returns>The colour(s) of a character.</returns>
    public Colour GetColour(GameCharacter character);

    /// <summary>
    /// Gets the controller of the character currently.
    /// </summary>
    /// <param name="characterId"></param>
    /// <returns>The player that controls the character.</returns>
    public Player GetController(GameCharacterId characterId);

    /// <summary>
    /// Gets the current DP of a character, including any applied DP modifications
    /// and minimum DP effects.
    /// </summary>
    /// <param name="character">The character we need to retrieve the DP for.</param>
    /// <returns>The effective DP of the character.</returns>
    public int GetDp(GameCharacter character);
    
    /// <summary>
    /// Gets the level of a character.
    /// </summary>
    /// <param name="character">The character we need to retrieve the level for.</param>
    /// <returns>The level of the character or <c>null</c> if there is no level.</returns>
    public int? GetLevel(GameCharacter character);

    /// <summary>
    /// Gets the name of a character's top card, or any aliases it has.
    /// </summary>
    /// <param name="character">The character to check.</param>
    /// <returns>Whether the character's top card has the name or alias.</returns>
    public int[] GetNames(GameCharacter character);

    /// <summary>
    /// Gets the maximum number of links the character can currently have.
    /// </summary>
    /// <param name="character">The character we need to retrieve the link limit for.</param>
    /// <returns>The effective maximum number of links.</returns>
    public int GetMaximumLinks(GameCharacter character);

    /// <summary>
    /// Gets the number of security cards the attacker checks when it attacks security
    /// (its security attack value), including applied effects.
    /// </summary>
    /// <param name="attacker">The attacking character.</param>
    /// <returns>
    /// The effective security attack value, or <c>null</c> if the character has none.
    /// </returns>
    public int? GetSecurityAttack(GameCharacter attacker);

    /// <summary>
    /// Checks if a character is able to attack.
    /// </summary>
    /// <remarks>
    /// A character that was put onto the field by the play rules (<c>PlayCardService.PlayCards</c>) cannot attack for the rest of the turn it was played in,
    /// unless an applied effect allows it (<see cref="AppliedEffect.Rush"/>, which is how &lt;Rush&gt; works).
    /// </remarks>
    /// <param name="character">The character that would attack.</param>
    /// <param name="checkAttackCost">
    /// If <c>true</c>, the character must also be able to pay its attack cost
    /// (see <see cref="IsAbleToPayAttackCost"/>). Pass <c>false</c> to ignore the cost.
    /// </param>
    /// <returns>If the character can attack.</returns>
    public bool IsAbleToAttack(GameCharacter character, bool checkAttackCost = true);

    /// <summary>
    /// Checks if the character's controller can pay the cost of attacking with it
    /// (for example, an attack cost imposed by applied effects).
    /// </summary>
    /// <param name="character">The character that would attack.</param>
    /// <returns>If the attack cost can be paid.</returns>
    public bool IsAbleToPayAttackCost(GameCharacter character);

    /// <summary>
    /// Checks if a character is able to be suspended.
    /// </summary>
    /// <param name="character">The character that would be suspended.</param>
    /// <param name="reasonAbility">The reason the character would be suspending.</param>
    /// <param name="reason">The reason the character is suspending.</param>
    /// <returns>If the character can suspend.</returns>
    public bool IsCanSuspend(GameCharacter character, AbilityId? reasonAbility = null, Reason reason = Reason.None);

    /// <summary>
    /// Checks if a character is currently a Digimon.
    /// </summary>
    /// <param name="character">The character to check.</param>
    /// <returns>If the character is a Digimon.</returns>
    public bool IsDigimon(GameCharacter character);

    /// <summary>
    /// Checks if a character is in the given location.
    /// <see cref="Location"/> is a flags enum, so a combined value can be passed.
    /// </summary>
    /// <param name="character">The character to check.</param>
    /// <param name="location">The location (or combination of locations) to check against.</param>
    /// <returns>If the character is in the location.</returns>
    public bool IsLocation(GameCharacter character, Location location);

    /// <summary>
    /// Checks if a character is currently a Tamer.
    /// </summary>
    /// <param name="character">The character to check.</param>
    /// <returns>If the character is a Tamer.</returns>
    public bool IsTamer(GameCharacter character);

    /// <summary>
    /// Checks if a character is still a valid character in the game, as opposed to a stale
    /// reference to one that has left play.
    /// </summary>
    /// <param name="character">The character to check.</param>
    /// <returns>If the character is valid.</returns>
    public bool IsValidCharacter(GameCharacter character);

    /// <summary>
    /// Whether a character has left the field, including one that has since been cleared away.
    /// </summary>
    /// <param name="characterId">The character to check has been removed.</param>
    /// <returns>Whether a character still exists.</returns>
    public bool IsRemoved(GameCharacterId characterId);
}