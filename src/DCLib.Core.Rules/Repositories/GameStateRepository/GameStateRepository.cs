namespace DCLib.Core.Rules.Repositories.GameStateRepository;

using Abstractions.Models;
using Abstractions.Services.GameStateService.Types;
using Abstractions.Types;
using Models;

internal sealed class GameStateRepository : IGameStateRepository
{
    private readonly Dictionary<AbilityId, int> abilityActivationCount = new();

    private AttackState? attackState = null;
    
    /// <summary>
    /// The memory gauge of the game, it will always be positive for player 0 (starting player), and negative for player 1 (other player).
    /// </summary>
    private int memory = 0;
    
    /// <summary>
    /// The total turn count of the game.
    /// </summary>
    private int turnCount = 0;

    /// <summary>
    /// The step number of the phase we are currently on.
    /// Should reset every time a phase is advanced.
    /// </summary>
    private int phaseStep = 0;

    /// <summary>
    /// The phase the current turn player is in.
    /// </summary>
    private TurnPhase turnPhase = TurnPhase.Unsuspend;
    
    /// <summary>
    /// The player whose turn it currently is.
    /// </summary>
    private Player turnPlayer;

    /// <inheritdoc/>
    public bool IsTurnEnding { get; private set; } = false;

    public void AddMemory(Player player, int updateMemory)
    {
        var modifier = GetMemoryModifier(player);
        memory += updateMemory * modifier;

        // The maximum amount of memory is 10, and the minimum is -10.
        memory = Math.Clamp(memory, -10, 10);
    }

    public bool AdvanceToAttackStep(AttackStep attackStepToAdvanceTo)
    {
        if (attackState is null)
        {
            return false;
        }

        // An attack can only move forward and skip steps but cannot go backwards.
        if (attackState.Step >= attackStepToAdvanceTo)
        {
            return false;
        }

        attackState.Step = attackStepToAdvanceTo;
        return true;
    }

    public void AdvanceToPhase(TurnPhase phaseToAdvanceTo)
    {
        turnPhase = phaseToAdvanceTo;
        phaseStep = 0;
    }

    public bool CanPayCost(Player player, int memoryCost)
    {
        // Get the memory for a specific player.
        var modifier = GetMemoryModifier(player);
        return ((memory * modifier) - memoryCost) >= -10;
    }

    public void ClearAttackSecurityCheck()
    {
        if (attackState is null)
        {
            return;
        }

        attackState.CurrentSecurityCheck = null;
    }

    public bool FinishAttack()
    {
        if (attackState?.Step is not AttackStep.AttackCleanup)
        {
            return false;
        }

        attackState = null;
        return true;

    }

    public AttackState? GetAttackState()
    {
        return attackState;
    }

    public int GetMemory(Player player)
    {
        // Get the memory for a specific player.
        var modifier = GetMemoryModifier(player);
        return memory * modifier;
    }

    public int GetTurnCount()
    {
        return turnCount;
    }

    public TurnPhase GetTurnPhase()
    {
        return turnPhase;
    }

    public int GetTurnPhaseStep()
    {
        return phaseStep;
    }

    public Player GetTurnPlayer()
    {
        return turnPlayer;
    }

    public int IncrementPhaseStep()
    {
        phaseStep++;
        return phaseStep;
    }

    public void SetAttackTarget(GameCharacterId attackTargetIdentifier)
    {
        if (attackState is null)
        {
            return;
        }

        attackState.Target = attackTargetIdentifier;
        attackState.TargetPlayer = null;
    }

    public void NewTurn()
    {
        turnCount++;
        turnPlayer = Player.InvertPlayer(turnPlayer);
        turnPhase = TurnPhase.Unsuspend;
        phaseStep = 0;
    }

    public void SetAttackTarget(Player player)
    {
        if (attackState is null)
        {
            return;
        }

        attackState.Target = null;
        attackState.TargetPlayer = player;
    }

    public bool SetMemory(Player player, int amount)
    {
        var previousMemory = GetMemoryModifier(player) * memory;
        var modifier = GetMemoryModifier(player);
        memory = Math.Clamp(amount * modifier, -10, 10);
        return previousMemory != memory;
    }

    public bool SetAttackPiercingApplied()
    {
        // As piercing cannot be unapplied, there is no need to have another method to set it back to false.
        if (attackState?.PiercingApplied is not false)
        {
            return false;
        }
        
        attackState.PiercingApplied = true;
        return true;
    }

    public int SetAttackSecurityCheck(GameCard card)
    {
        if (attackState is null)
        {
            return 0;
        }

        attackState.CurrentSecurityCheck = card.GlobalId;
        return attackState.SecurityCheckCount++;
    }

    public bool SetTurnEndingStep(bool isTurnEnd)
    {
        if (IsTurnEnding == isTurnEnd)
        {
            return false;
        }

        IsTurnEnding = isTurnEnd;
        return true;

    }

    public bool StartAttack(GameCharacterId attackerIdentifier, Player attackingPlayer, GameCharacterId targetIdentifier, Player defendingPlayer)
    {
        if (attackState is not null)
        {
            return false;
        }
        
        attackState = new AttackState(attackerIdentifier,attackingPlayer, targetIdentifier, null, defendingPlayer, AttackStep.Declaration);
        return true;
    }

    public bool StartAttack(GameCharacterId attackerIdentifier, Player attackingPlayer, Player targetPlayer)
    {
        if (attackState is not null)
        {
            return false;
        }

        attackState = new AttackState(attackerIdentifier, attackingPlayer, null, targetPlayer, targetPlayer, AttackStep.Declaration);
        return true;
    }

    private int GetMemoryModifier(Player player)
    {
        // Record the memory based on the game's starting player (0/false) as the positive.
        // As such, the other player (1/true) would be the negative.
        return (bool)player ? -1 : 1;
    }
}