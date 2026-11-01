namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Services.GameStateService;
using Abstractions.Types;
using Repositories.GameStateRepository;

internal sealed class GameStateService : IGameStateService
{
    private readonly IGameStateRepository gameStateRepository;

    public GameStateService(IGameStateRepository gameStateRepository)
    {
        this.gameStateRepository = gameStateRepository;
    }
    
    public TurnPhase GetTurnPhase() => gameStateRepository.GetTurnPhase();
}