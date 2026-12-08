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
    /// Changes the player's memory by an amount, as an effect does ("gain 3 memory", "lose 2 memory").
    /// </summary>
    /// <remarks>
    /// Memory is held from the player's own perspective and cannot go beyond -10 or 10, so the change can be smaller than requested.
    /// Losing memory is a negative <paramref name="amount"/>. Paying a cost is a different action and is not done through this method.
    /// </remarks>
    /// <param name="player">The player whose memory changes.</param>
    /// <param name="amount">How much memory the player gains. A negative number is memory lost.</param>
    /// <returns>How much the player's memory actually changed, after it was kept between -10 and 10.</returns>
    public int GainMemory(Player player, int amount);

    /// <summary>
    /// Gets the player's memory. This is used for testing purposes only.
    /// </summary>
    /// <param name="player">The player we are getting the memory from's POV.</param>
    /// <returns>The player's memory value.</returns>
    public int GetMemory(Player player);
    
    /// <summary>
    /// Gets how far the paid cost of the play or procedure being interrupted has come down so far, including what an earlier window of it already gave.
    /// </summary>
    /// <param name="trigger">The interrupt window that is open: for example <see cref="TriggerEvent.Played"/> or <see cref="TriggerEvent.PlayInterrupt"/>.</param>
    /// <returns>The total reduction so far, or 0 when that window is not the one currently open.</returns>
    public int GetReducedPaidCost(TriggerEvent trigger);

    /// <summary>
    /// Loses memory from a player's total memory pool.
    /// </summary>
    /// <param name="player">The player whose memory is being modified</param>
    /// <param name="amount">The amount of memory to lose (positive value)</param>
    /// <returns>The actual amount of memory lost after clamping, or 0 if no change occurred</returns>
    public int LoseMemory(Player player, int amount);

    /// <summary>
    /// Reduces the paid memory cost of the play or procedure that is being interrupted.
    /// </summary>
    /// <param name="trigger">The interrupt window that is open: for example <see cref="TriggerEvent.Played"/> or <see cref="TriggerEvent.PlayInterrupt"/>.</param>
    /// <param name="reduceBy">How much to reduce the paid cost by.</param>
    /// <returns>True if the cost was reduced, false if that window is not the one currently open.</returns>
    public bool ReducePaidCost(TriggerEvent trigger, int reduceBy);

    /// <summary>
    /// Sets the player's memory to the given value. This is used for testing purposes only.
    /// </summary>
    /// <param name="player">The player whose perspective the new memory will be from.</param>
    /// <param name="memory">The memory value to set.</param>
    /// <returns>If the memory was set.</returns>
    public bool SetMemory(Player player, int memory);
}
