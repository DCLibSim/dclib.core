namespace DCLib.Core.Rules.Abstractions.Services.ICharacterService;

using Models;

/// <summary>
/// Service responsible for managing character-related actions and interactions, such as whether it is a Digimon, Tamer, can digivolve, etc.
/// </summary>
public interface ICharacterService
{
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