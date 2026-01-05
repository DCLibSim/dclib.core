namespace DCLib.Core.Services.GameplayService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Repositories.AbilityRepository;
using DCLib.Core.Repositories.GameCardRepository;
using DCLib.Core.Repositories.GameFieldRepository;
using DCLib.Core.Repositories.GameInstanceRepository;
using DCLib.Core.Repositories.GameStateRepository;

/// <summary>
/// Defines the rules and the actions performable by effects on the game state.
/// </summary>
internal sealed class GameplayService
{
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameInstanceRepository gameInstanceRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;

    public GameplayService(IGameCardRepository gameCardRepository,
        IGameInstanceRepository gameInstanceRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository)
    {
        this.gameCardRepository = gameCardRepository;
        this.gameInstanceRepository = gameInstanceRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
    }

    public int PlayCards(IEnumerable<GameCardId> gameCardIds, Player? player = null)
    {
        var successfulPlays = 0;
        foreach (var gameCardId in gameCardIds)
        {
            var gameCard = gameCardRepository.Get(gameCardId);
            player ??= gameFieldRepository.GetCardController(gameCardId);
            if (gameCard is null || player is null)
            {
                continue;
            }

            // Trigger immediate effects.

            // Resolve immediate effects.

            // Perform DigiXros and/or Assembly to reduce play cost.

            // Pay memory cost.
            gameStateRepository.AddMemory(player.Value, -gameCard.CardData.Cost);

            // Create new field instance.
            var instance = gameInstanceRepository.Create(gameCardId);
            gameFieldRepository.AddInstance(player.Value, instance.FieldIdentifier, Location.BattleArea);

            // Increment the cards played by this action.
            successfulPlays++;
        }

        // Trigger on play abilities.
        

        return successfulPlays;
    }
}
