namespace DCLib.Core.Rules.AtomicActions.Memory;

using Abstractions.Types;
using Repositories.GameStateRepository;

internal sealed class MemoryService : IMemoryService
{
    private readonly IGameStateRepository gameStateRepository;

    public MemoryService(IGameStateRepository gameStateRepository)
    {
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

    public int LoseMemory(Player player, int amount)
    {
        // As gaining memory and losing memory are not the same *action*, we need to define them separately.
        // Get the initial memory so we can track and return the change in memory from this action.
        var initialMemory = gameStateRepository.GetMemory(player);
        
        // Change the memory, let the repository clamp it down to between 10 and -10 as required.
        gameStateRepository.AddMemory(player, -amount);
        
        // TODO: Trigger events fired from a change in memory without the reason of paying memory.
        // We may need a Reason parameter for determining if an effect lost memory for a player or gained memory for a player.

        return gameStateRepository.GetMemory(player) - initialMemory;
    }

    public bool SetMemory(Player player, int newMemory)
    {
        return gameStateRepository.SetMemory(player, newMemory);
        
        // TODO: Trigger events from changes in memory.
    }
}