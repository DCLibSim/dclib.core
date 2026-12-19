namespace DCLib.Core.Rules.Repositories.GameStateRepository;

using Abstractions.Models;
using Abstractions.Services.GameStateService.Types;
using Abstractions.Types;
using GameStateChangeTracker;
using Models;

internal interface IGameStateRepository
{
    /// <summary>
    /// A property for determining if the current turn is in the process of ending (has just triggered end of turn effects).
    /// </summary>
    public bool IsTurnEnding { get; }
    
    /// <summary>
    /// Sets the step of the attack in progress.
    /// </summary>
    /// <remarks>
    /// This does not check the order of the steps. Whether a step change is allowed (an attack normally only moves forward)
    /// is decided by the attack service.
    /// </remarks>
    /// <param name="attackStepToAdvanceTo">The attack step to move to.</param>
    /// <returns>If the attack step was advanced to.</returns>
    [MutatesGameState]
    public bool AdvanceToAttackStep(AttackStep attackStepToAdvanceTo);
    
    /// <summary>
    /// Advances the game state to the next phase based on the current phase.
    /// </summary>
    /// <param name="phaseToAdvanceTo">The phase we are advancing to.</param>
    [MutatesGameState]
    public void AdvanceToPhase(TurnPhase phaseToAdvanceTo);
    
    /// <summary>
    /// Checks if a player is allowed to pay a cost of X memory.
    /// </summary>
    /// <param name="player">The player trying to pay the cost.</param>
    /// <param name="memoryCost">The memory cost the player is attempting to pay.</param>
    /// <returns>If the player is allowed to pay that amount of memory.</returns>
    public bool CanPayCost(Player player, int memoryCost);

    /// <summary>
    /// Cleans up the attack state.
    /// </summary>
    /// <returns>If the attack was actually cleared.</returns>
    [MutatesGameState]
    public bool FinishAttack();
    
    /// <summary>
    /// Gets all information state-based information related to an ongoing attack.
    /// </summary>
    /// <returns>The attack step, the attacker, the attack target.</returns>
    public AttackState? GetAttackState();
    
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
    [MutatesGameState]
    public void NewTurn();

    /// <summary>
    /// Adds memory to the memory gauge based on the player.
    /// </summary>
    /// <param name="player">The player that is gaining memory.</param>
    /// <param name="updateMemory">The memory to gain (positive) or lose (negative).</param>
    [MutatesGameState]
    public void AddMemory(Player player, int updateMemory);
    
    /// <summary>
    /// Gets the memory for a specific player.
    /// </summary>
    /// <param name="player">The player to retrieve the memory for.</param>
    /// <returns>The player's memory, a negative value means the memory is on the other player's side.</returns>
    public int GetMemory(Player player);
    
    /// <summary>
    /// Gets the current step of the turn phase, which is used to determine which action is to be performed next in a phase.
    /// </summary>
    /// <returns>The step of the phase.</returns>
    public int GetTurnPhaseStep();
    
    /// <summary>
    /// Increments the current step of the turn phase, which is used to determine which action is to be performed next in a phase.
    /// </summary>
    /// <returns>The step of the phase.</returns>
    [MutatesGameState]
    public int IncrementPhaseStep();
    
    /// <summary>
    /// Sets the attack target for the current attack, which will be used for determine which character is battling.
    /// </summary>
    /// <param name="attackTargetIdentifier">The character that the attacker will be targeting.</param>
    [MutatesGameState]
    public void SetAttackTarget(GameCharacterId attackTargetIdentifier);

    /// <summary>
    /// Sets the attack target for the current attack to a player.
    /// </summary>
    /// <param name="player">The player that the attack is targeting.</param>
    [MutatesGameState]
    public void SetAttackTarget(Player player);
    
    /// <summary>
    /// Sets the memory gauge to a specific amount.
    /// </summary>
    /// <param name="player">The player to set the memory for.</param>
    /// <param name="amount">The amount to set the memory to.</param>
    [MutatesGameState]
    public bool SetMemory(Player player, int amount);
    
    /// <summary>
    /// Sets the attack state as piercing having been applied.
    /// </summary>
    /// <returns>If piercing was applied this time around.</returns>
    /// <remarks>The game state doesn't actually affect continuous effects if piercing has succeeded. So we don't mutate game state.</remarks>
    public bool SetAttackPiercingApplied();

    /// <summary>
    /// Sets the security check currently being performed in this battle.
    /// Only one security check can happen at a time, but multiple security checks can happen in an attack.
    /// </summary>
    /// <param name="card">The card in security that will be checked against.</param>
    /// <returns>The number of security checks performed during this battle.</returns>
    [MutatesGameState]
    public int SetAttackSecurityCheck(GameCard card);
    
    /// <summary>
    /// Sets if the turn is in the ending step of the game, which is used to determine whether to advance to the next turn after all
    /// abilities have resolved.
    /// </summary>
    /// <param name="isTurnEnd">If the turn ending step was changed in value.</param>
    /// <returns></returns>
    [MutatesGameState]
    public bool SetTurnEndingStep(bool isTurnEnd);

    /// <summary>
    /// Starts the attack with the given attacker and target.
    /// </summary>
    /// <param name="attackerIdentifier">The character declaring the attack.</param>
    /// <param name="attackingPlayer"></param>
    /// <param name="targetIdentifier">The character that will be battled.</param>
    /// <param name="defendingPlayer"></param>
    /// <returns>If the attack was started.</returns>
    [MutatesGameState]
    public bool StartAttack(GameCharacterId attackerIdentifier, Player attackingPlayer, GameCharacterId targetIdentifier, Player defendingPlayer);

    /// <summary>
    /// Starts the attack with the given attacker and target player.
    /// </summary>
    /// <param name="attackerIdentifier">The character declaring the attack.</param>
    /// <param name="attackingPlayer"></param>
    /// <param name="targetPlayer">The player that is being attacked.</param>
    /// <returns>If the attack was started.</returns>
    [MutatesGameState]
    public bool StartAttack(GameCharacterId attackerIdentifier, Player attackingPlayer, Player targetPlayer);
}