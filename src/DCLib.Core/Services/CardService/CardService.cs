namespace DCLib.Core.Services.CardService;

using DCLib.Core.Game.Models;
using DCLib.Core.Repositories.GameCardRepository;
using DCLib.Core.Repositories.GameFieldRepository;
using DCLib.Core.Repositories.GameStateRepository;

internal sealed class CardService : ICardService
{
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;

    public CardService(IGameCardRepository gameCardRepository, IGameFieldRepository gameFieldRepository, IGameStateRepository gameStateRepository)
    {
        this.gameCardRepository = gameCardRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
    }

    public int? GetCardName(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)?.CardData.CardName;
    }

    public bool CardIsPlayable(GameCardId gameCardId)
    {
        var card = gameCardRepository.Get(gameCardId) ?? throw new InvalidOperationException($"Card was not found for {gameCardId}.");
        var memoryCost = card.CardData.Cost;
        var player = gameFieldRepository.GetCardController(gameCardId) ?? throw new InvalidOperationException($"Card {gameCardId} does not have a controller.");
        return gameStateRepository.CanPayCost(player, memoryCost);
    }
}
