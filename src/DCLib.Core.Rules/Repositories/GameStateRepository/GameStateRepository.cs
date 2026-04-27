namespace DCLib.Core.Rules.Repositories.GameStateRepository;

using Abstractions.Models;
using Abstractions.Types;

internal sealed class GameStateRepository : IGameStateRepository
{
    private readonly Dictionary<AbilityId, int> abilityActivationCount = new();
    
    private int memory = 0;
    
    private int turnCount = 0;

    private TurnPhase turnPhase = TurnPhase.Unsuspend;
    
    private Player turnPlayer;

    public void AddMemory(Player player, int updateMemory)
    {
        var modifier = GetMemoryModifier(player);
        memory += updateMemory * modifier;

        // The maximum amount of memory is 10, and the minimum is -10.
        memory = Math.Clamp(memory, -10, 10);
    }
    
    public void AdvanceToBreeding()
    {
        if (turnPhase is not TurnPhase.Draw)
        {
            throw new InvalidOperationException("Can only advance to breeding phase from the draw phase.");
        }

        turnPhase = TurnPhase.Breeding;
    }

    public void AdvanceToDraw()
    {
        if (turnPhase is not TurnPhase.Unsuspend)
        {
            throw new InvalidOperationException("Can only advance to draw phase from the unsuspend phase.");
        }

        turnPhase = TurnPhase.Draw;
    }
    
    public void AdvanceToMain()
    {
        if (turnPhase is not TurnPhase.Breeding)
        {
            throw new InvalidOperationException("Can only advance to main phase from the breeding phase.");
        }

        turnPhase = TurnPhase.Main;
    }

    public bool CanPayCost(Player player, int memoryCost)
    {
        // Get the memory for a specific player.
        var modifier = GetMemoryModifier(player);
        return ((memory * modifier) - memoryCost) > -10;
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

    public Player GetTurnPlayer()
    {
        return turnPlayer;
    }

    public void NewTurn()
    {
        turnCount++;
        turnPlayer = Player.InvertPlayer(turnPlayer);
        turnPhase = TurnPhase.Unsuspend;
    }

    public void SetMemory(int amount)
    {
        memory = Math.Clamp(amount, -10, 10);
    }

    private int GetMemoryModifier(Player player)
    {
        // Record the memory based on the game's starting player (0/false) as the positive.
        // As such, the other player (1/true) would be the negative.
        return (bool)player ? -1 : 1;
    }
}