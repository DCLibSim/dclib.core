namespace DCLib.Core.Rules.Abstractions.Services.CharacterService;

using Data.Types;
using Models;

/// <summary>
/// The public API for making actions and getting information about characters.
/// </summary>
public partial interface ICharacterService
{
    /// <summary>
    /// Gets the colour(s) of a character.
    /// </summary>
    /// <param name="characterId">The character to retrieve the colour-value of.</param>
    /// <returns>The colour flag(s) of the character.</returns>
    public Colour GetColour(GameCharacterId characterId);
    
    /// <summary>
    /// Gets the DP-value of a character.
    /// </summary>
    /// <param name="characterId">The character retrieve the DP-value of.</param>
    /// <returns>The DP-value of the character.</returns>
    public int GetDp(GameCharacterId characterId);
    
    /// <summary>
    /// Gets the level of a character.
    /// </summary>
    /// <param name="characterId">The character to retrieve the level of.</param>
    /// <returns>The character's level, or <see langword="null"/> if the character has no level.</returns>
    public int? GetLevel(GameCharacterId characterId);

    /// <summary>
    /// Gets the name of a character's top card, or any aliases it has.
    /// </summary>
    /// <param name="characterId">The character to retrieve the name of.</param>
    /// <returns>The name(s) of the character's top card.</returns>
    public int[] GetNames(GameCharacterId characterId);
}