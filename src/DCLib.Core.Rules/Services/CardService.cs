namespace DCLib.Core.Rules.Services;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using Repositories.GameCardRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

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

    public string? GetCardSetId(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)?.CardData.SetId;
    }

    public bool CardIsPlayable(GameCardId gameCardId)
    {
        var card = gameCardRepository.Get(gameCardId) ?? throw new InvalidOperationException($"Card was not found for {gameCardId}.");
        var memoryCost = card.CardData.Cost;
        var player = gameFieldRepository.GetCardController(gameCardId) ?? throw new InvalidOperationException($"Card {gameCardId} does not have a controller.");
        return gameStateRepository.CanPayCost(player, memoryCost);
    }
}
