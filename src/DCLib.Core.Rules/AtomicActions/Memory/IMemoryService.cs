namespace DCLib.Core.Rules.AtomicActions.Memory;

using Abstractions.Types;

/// <summary>
/// A service for manipulating the memory value of the game in reference to a player.
/// </summary>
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