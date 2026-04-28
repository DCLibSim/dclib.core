namespace DCLib.Core.Rules.Services;

using Abstractions.Types;
using Repositories.GameStateRepository;

/// <summary>
/// Defines the functions an effect or ability can perform against a Player.
/// </summary>
internal sealed class PlayerService
{
    private readonly IGameStateRepository gameStateRepository;

    public PlayerService(IGameStateRepository gameStateRepository)
    {
        this.gameStateRepository = gameStateRepository;
    }
    
    public int SetMemory(Player targetPlayer, int amount)
    {
        gameStateRepository.SetMemory(targetPlayer, amount);
        return gameStateRepository.GetMemory(targetPlayer);
    }
}