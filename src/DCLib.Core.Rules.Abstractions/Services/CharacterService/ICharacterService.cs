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
}