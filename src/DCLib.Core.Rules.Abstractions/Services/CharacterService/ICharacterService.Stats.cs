namespace DCLib.Core.Rules.Abstractions.Services.CharacterService;

using Models;

public partial interface ICharacterService
{
    /// <summary>
    /// Gets the DP-value of a character.
    /// </summary>
    /// <param name="characterId">The character retrieve the DP-value of.</param>
    /// <returns>The DP-value of the character.</returns>
    public int GetDp(GameCharacterId characterId);
}