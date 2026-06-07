namespace DCLib.Core.Rules.AtomicActions;

using Abstractions.Models;
using Abstractions.Types;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

/// <summary>
/// A service for handling atomic game state changes (drawing, suspending) that are used by other more complex game state actions (e.g. attacking, digivolving).
/// </summary>
internal sealed class AtomicActionService
{
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;

    public AtomicActionService(
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository)
    {
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
    }

    public int GainMemory(Player player, int amount)
    {
        // Get the initial memory so we can track and return the change in memory from this action.
        var initialMemory = gameStateRepository.GetMemory(player);
        
        // Change the memory, let the repository clamp it down to between 10 and -10 as required.
        gameStateRepository.AddMemory(player, amount);
        
        // TODO: Trigger events fired from a change in memory without the reason of paying memory.
        // We may need a Reason parameter for determining if an effect lost memory for a player or gained memory for a player.

        return gameStateRepository.GetMemory(player) - initialMemory;
    }
    
    public bool PayCost(Player player, int cost)
    {
        if (!gameStateRepository.CanPayCost(player, cost))
        {
            return false;
        }

        gameStateRepository.AddMemory(player, -cost);
        
        // TODO: Trigger events from changes in memory, with the specific reason of paying memory.
        return true;
    }

    public bool SetMemory(Player player, int newMemory)
    {
        return gameStateRepository.SetMemory(player, newMemory);
        
        // TODO: Trigger events from changes in memory.
    }
    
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