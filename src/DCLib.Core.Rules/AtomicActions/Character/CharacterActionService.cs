namespace DCLib.Core.Rules.AtomicActions.Character;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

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

/// <summary>
/// A service for handling atomic game state changes (suspending) that are used by other more complex game state actions (e.g. attacking).
/// </summary>
internal sealed class CharacterActionService : ICharacterActionService
{
    public bool Suspend(GameCharacter character)
    {
        return Suspend([character]) > 0;
    }

    public int Suspend(HashSet<GameCharacter> characters)
    {
        var suspendedCharacters = new List<GameCharacter>(characters);
        foreach (var character in characters)
        {
            if (character.Suspended is Position.Suspended)
            {
                continue;
            }
            
            // TODO: Check that the character has no applied effect that prevents it from suspending.

            character.Suspended = Position.Suspended;
            suspendedCharacters.Add(character);
        }
        
        // TODO: Trigger events from suspending a Digimon or Tamer.
        return suspendedCharacters.Count;
    }
    
    public bool Unsuspend(GameCharacter character)
    {
        return Unsuspend([character]) > 0;
    }

    public int Unsuspend(IEnumerable<GameCharacter> characters)
    {
        var unsuspendedCharacters = new List<GameCharacter>(characters);
        foreach (var character in characters)
        {
            if (character.Suspended is Position.Unsuspended)
            {
                continue;
            }
            
            // TODO: Check that the character has no applied effect that prevents it from unsuspending.

            character.Suspended = Position.Unsuspended;
            unsuspendedCharacters.Add(character);
        }
        
        // TODO: Trigger events from unsuspending a Digimon or Tamer.
        return unsuspendedCharacters.Count;
    }
}