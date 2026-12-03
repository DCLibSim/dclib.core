namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;

public partial interface IGameStateService
{
    /// <summary>
    /// Gets whether the player can pay a memory cost, as the rules see it: paying must not take the player's memory below the lowest it may go.
    /// </summary>
    /// <param name="player">The player who would pay the cost.</param>
    /// <param name="memoryCost">The memory cost to pay. It may be zero or negative.</param>
    /// <returns>True if the player can pay the cost.</returns>
    public bool CanPayCost(Player player, int memoryCost);

    /// <summary>
    /// Gets the player's memory. This is used for testing purposes only.
    /// </summary>
    /// <param name="player">The player we are getting the memory from's POV.</param>
    /// <returns>The player's memory value.</returns>
    public int GetMemory(Player player);
    
    /// <summary>
    /// Sets the player's memory to the given value. This is used for testing purposes only.
    /// </summary>
    /// <param name="player">The player whose perspective the new memory will be from.</param>
    /// <param name="memory">The memory value to set.</param>
    /// <returns>If the memory was set.</returns>
    public bool SetMemory(Player player, int memory);
}
