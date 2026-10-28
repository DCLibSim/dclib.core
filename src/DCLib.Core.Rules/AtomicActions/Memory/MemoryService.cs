namespace DCLib.Core.Rules.AtomicActions.Memory;

using Abstractions.Types;
using Repositories.GameStateRepository;

internal interface IMemoryService
{
    /// <summary>
    /// Gains this specific player memory.
    /// </summary>
    /// <param name="player">The player to gain the memory.</param>
    /// <param name="amount">The amount of memory that player gains.</param>
    /// <returns>How much memory was gained.</returns>
    public int GainMemory(Player player, int amount);
    
    /// <summary>
    /// Gets a player to pay a memory cost.
    /// </summary>
    /// <param name="player">The player paying the cost.</param>
    /// <param name="cost">The amount of memory it costs.</param>
    /// <returns>If the cost was successfully paid.</returns>
    public bool PayCost(Player player, int cost);
    
    /// <summary>
    /// Sets a player's memory to a particular value.
    /// </summary>
    /// <param name="player">The player whose perspective we are setting the memory to.</param>
    /// <param name="newMemory">The new memory of that player.</param>
    /// <returns>If the memory was successfully changed.</returns>
    public bool SetMemory(Player player, int newMemory);
}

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

    public bool SetMemory(Player player, int newMemory)
    {
        return gameStateRepository.SetMemory(player, newMemory);
        
        // TODO: Trigger events from changes in memory.
    }
}