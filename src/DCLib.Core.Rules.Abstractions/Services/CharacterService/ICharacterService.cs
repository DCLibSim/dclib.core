namespace DCLib.Core.Rules.Abstractions.Services.CharacterService;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Service responsible for managing character-related actions and interactions, such as whether it is a Digimon, Tamer, can digivolve, etc.
/// </summary>
public interface ICharacterService
{
    /// <summary>
    /// Gets the current controller of a character.
    /// </summary>
    /// <param name="character">The character's identifier.</param>
    /// <returns>The player whose field that the character belongs to.</returns>
    public Player GetController(GameCharacterId character);

    /// <summary>
    /// Shifts the top card of a Digimon down, and adds a new card as the top card.
    /// </summary>
    /// <param name="characterId">The character being digivolved.</param>
    /// <param name="cardId">The card being digivolved into.</param>
    /// <param name="reasonPlayer">The player that caused the digivolution.</param>
    /// <returns></returns>
    public bool DigivolveCharacter(GameCharacterId characterId, GameCardId cardId, Player reasonPlayer);
    
    /// <summary>
    /// Creates a character for the specified player in the specified location.
    /// </summary>
    /// <param name="reasonPlayer">The player to create the character for.</param>
    /// <param name="gameCardId">The card to use as the base of the character.</param>
    /// <param name="location">The location to create the character initially.</param>
    /// <returns>If the character was created.</returns>
    public GameCharacterId PlayCharacter(Player reasonPlayer, GameCardId gameCardId, Location location);
    
    /// <summary>
    /// Checks if the game character is a Digimon.
    /// </summary>
    /// <param name="characterId">The character's identifier.</param>
    /// <returns>If the Game Character is a Digimon. Returns null if the Character does not exist.</returns>
    public bool? IsDigimon(GameCharacterId characterId);
    
    /// <summary>
    /// Checks if the game character is digivolveable, meaning it can digivolve into a Digimon.
    /// This is true for Characters (both Digimon and Tamers) that don't have an effect preventing them from digivolving.
    /// If the character doesn't exist, returns null.
    /// </summary>
    /// <param name="characterId">The character's identifier.</param>
    /// <returns>If the character does not have the prevent digivolve effect. Returns null if the Character does not exist.</returns>
    public bool? IsDigivolveable(GameCharacterId characterId);
    
    /// <summary>
    /// Checks if the game character is a Tamer.
    /// </summary>
    /// <param name="characterId">The character's identifier.</param>
    /// <returns>If the Game Character is a Tamer. Returns null if the Character does not exist.</returns>
    public bool? IsTamer(GameCharacterId characterId);
}