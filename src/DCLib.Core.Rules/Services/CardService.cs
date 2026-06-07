namespace DCLib.Core.Rules.Services;

using Abstractions.Types;
using AtomicActions;
using Data;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using Repositories.AbilityRepository;
using Repositories.GameCardRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

internal sealed class CardService : ICardService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly MoveZoneService moveZoneService;

    public CardService(
        IAbilityRepository abilityRepository,
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        MoveZoneService moveZoneService)
    {
        this.abilityRepository = abilityRepository;
        this.gameCardRepository = gameCardRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.moveZoneService = moveZoneService;
    }
    
    public GameCardId CreateToken(Player player, Card card, Location location)
    {
        return moveZoneService.CreateToken(player, card, location);
    }

    public int GetCardMemoryCost(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)?.CardData.Cost ?? -1;
    }

    public int? GetCardName(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)?.CardData.CardName;
    }

    public string? GetCardSetId(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)?.CardData.SetId;
    }

    public Player GetController(GameCardId gameCardId)
    {
        return gameFieldRepository.GetCardController(gameCardId) 
               ?? throw new InvalidOperationException($"Card {gameCardId} does not have a controller.");
    }

    public bool CardIsPlayable(GameCardId gameCardId)
    {
        var card = gameCardRepository.Get(gameCardId) ?? throw new InvalidOperationException($"Card was not found for {gameCardId}.");
        var memoryCost = card.CardData.Cost;
        var player = gameFieldRepository.GetCardController(gameCardId) ?? throw new InvalidOperationException($"Card {gameCardId} does not have a controller.");
        return gameStateRepository.CanPayCost(player, memoryCost);
    }
}
