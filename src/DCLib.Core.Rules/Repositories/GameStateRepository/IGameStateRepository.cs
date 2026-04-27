namespace DCLib.Core.Rules.Repositories.GameStateRepository;

using Abstractions.Types;

internal interface IGameStateRepository
{
    /// <summary>
    /// Advances the game state to the breeding phase.
    /// </summary>
    public void AdvanceToBreeding();
    
    /// <summary>
    /// Advances the game state to the draw phase.
    /// </summary>
    public void AdvanceToDraw();
    
    /// <summary>
    /// Advances the game state to the main phase.
    /// </summary>
    public void AdvanceToMain();
    
    /// <summary>
    /// Gets the information about what the turn count currently is.
    /// </summary>
    /// <returns>The current game's turn count.</returns>
    public int GetTurnCount();
    
    /// <summary>
    /// Gets the phase of the turn the game is on right now.
    /// </summary>
    /// <returns>The current turn's phase.</returns>
    public TurnPhase GetTurnPhase();
    
    /// <summary>
    /// Gets the information about which player's turn it is right now.
    /// </summary>
    /// <returns>The player whose turn it currently is.</returns>
    public Player GetTurnPlayer();

    /// <summary>
    /// Advances the game to the next turn.
    /// </summary>
    public void NewTurn();

    /// <summary>
    /// Adds memory to the memory gauge based on the player.
    /// </summary>
    /// <param name="player">The player that is gaining memory.</param>
    /// <param name="updateMemory">The memory to gain (positive) or lose (negative).</param>
    public void AddMemory(Player player, int updateMemory);
    
    /// <summary>
    /// Gets the memory for a specific player.
    /// </summary>
    /// <param name="player">The player to retrieve the memory for.</param>
    /// <returns>The player's memory, a negative value means the memory is on the other player's side.</returns>
    public int GetMemory(Player player);

    /// <summary>
    /// Sets the memory gauge to a specific amount.
    /// </summary>
    /// <param name="amount">The amount to set the memory to.</param>
    public void SetMemory(int amount);

    public bool CanPayCost(Player player, int memoryCost);
}