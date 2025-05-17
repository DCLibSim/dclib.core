namespace DCLib.Core.Services.GameService;

using DCLib.Core.Data;
using DCLib.Core.Game;
using DCLib.Core.Services.GameMessageService;

/// <summary>
/// The orchestrator and manager of the game, it interprets the open-game state actions of the game.
/// </summary>
internal sealed class GameService
{
    private readonly IGameMessageService gameMessageService;

    private Game? _game;

    public GameService(IGameMessageService gameMessageService)
    {
        this.gameMessageService = gameMessageService;
    }

    public async Task StartGameAsync(IEnumerable<Card> player0, IEnumerable<Card> player1, CancellationToken cancellationToken)
    {
        this._game = new Game(gameMessageService, player0, player1);

        while (true)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            await HandleAsync(cancellationToken);
        }
    }

    private async Task HandleAsync(CancellationToken cancellationToken = default)
    {
        if (Game.ImmediateAbilityStack.Count > 0)
        {
            // Resolve Immediate abilities
        }
        else if (Game.AbilityStack.Count > 0)
        {
            // Resolve normal ability stack.
        }
        else
        {
            // Open Game State Options
        }
    }

    private Game Game => _game ?? throw new NullReferenceException("Game has not been started, and cannot be retrieved.");
}