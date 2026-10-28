namespace DCLib.Core.Rules.AtomicActions.Character;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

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