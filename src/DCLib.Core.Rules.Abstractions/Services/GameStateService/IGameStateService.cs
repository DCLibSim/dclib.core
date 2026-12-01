namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;

/// <summary>
/// The public API for getting information about the current game state.
/// </summary>
public partial interface IGameStateService
{
    /// <summary>
    /// Sets the player's memory to the given value. This is used for testing purposes only.
    /// </summary>
    /// <param name="player">The player whose perspective the new memory will be from.</param>
    /// <param name="memory">The memory value to set.</param>
    /// <returns>If the memory was set.</returns>
    public bool SetMemory(Player player, int memory);

    /// <summary>
    /// Gets the player's memory from their own perspective.
    /// </summary>
    /// <param name="player">The player to get the memory for.</param>
    /// <returns>The player's memory, from -10 to 10.</returns>
    public int GetMemory(Player player);
}