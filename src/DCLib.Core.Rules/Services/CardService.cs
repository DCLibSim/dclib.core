namespace DCLib.Core.Rules.Services;

using Abstractions.Types;
using AtomicActions;
using Data;
using DCLib.Core.Rules.Abstractions.Models;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

internal sealed class CardService : ICardService
{
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly MoveZoneService moveZoneService;

    public CardService(
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        MoveZoneService moveZoneService)
    {
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.moveZoneService = moveZoneService;
    }
    
    public GameCardId CreateToken(Player player, Card card, Location location)
    {
        return moveZoneService.CreateToken(player, card, location);
    }

    public int GetCardMemoryCost(GameCard gameCard)
    {
        return gameCard.CardData.Cost;
    }

    public int? GetCardName(GameCard gameCard)
    {
        return gameCard.CardData.CardName;
    }

    public string? GetCardSetId(GameCard gameCard)
    {
        return gameCard.CardData.SetId;
    }

    public Player GetController(GameCard gameCard)
    {
        return gameFieldRepository.GetCardController(gameCard.FieldId)
               ?? throw new InvalidOperationException($"Card {gameCard.FieldId} does not have a controller.");
    }

    public bool CardIsPlayable(GameCard gameCard)
    {
        var memoryCost = gameCard.CardData.Cost;
        var player = gameFieldRepository.GetCardController(gameCard.FieldId)
                     ?? throw new InvalidOperationException($"Card {gameCard.FieldId} does not have a controller.");
        return gameStateRepository.CanPayCost(player, memoryCost);
    }
}
