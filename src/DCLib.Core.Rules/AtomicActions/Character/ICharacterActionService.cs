namespace DCLib.Core.Rules.AtomicActions.Character;

using Abstractions.Models;

/// <summary>
/// A service that performs simple actions against a player.
/// </summary>
internal interface ICharacterActionService
{
    /// <summary>
    /// Suspends a single character.
    /// </summary>
    /// <param name="character">The character to suspend.</param>
    /// <returns>If the character was successfully suspended.</returns>
    public bool Suspend(GameCharacter character);
    
    /// <summary>
    /// Suspends multiple characters at once.
    /// </summary>
    /// <param name="characters">The character(s) to suspend.</param>
    /// <returns>The number of characters that were suspended.</returns>
    public int Suspend(HashSet<GameCharacter> characters);
    
    /// <summary>
    /// Unsuspends a single character.
    /// </summary>
    /// <param name="character">The character to unsuspend.</param>
    /// <returns>If the character was successfully unsuspended.</returns>
    public bool Unsuspend(GameCharacter character);
    
    /// <summary>
    /// Unsuspends multiple characters at once.
    /// </summary>
    /// <param name="characters">The character(s) to unsuspend.</param>
    /// <returns>The number of characters that were unsuspended.</returns>
    public int Unsuspend(IEnumerable<GameCharacter> characters);
}