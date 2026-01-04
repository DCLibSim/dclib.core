namespace DCLib.Core.Services.CardService;

using AbilityService;
using Data.Types;
using Game.Models;
using Repositories.GameCardRepository;
using Repositories.GameFieldRepository;
using Repositories.GameInstanceRepository;

internal sealed class CardService
{
    private readonly IGameCardRepository cardRepository;
    private readonly IGameInstanceRepository gameInstanceRepository;
    private readonly IGameFieldRepository gameFieldRepository;

    public CardService(IGameCardRepository cardRepository, IGameInstanceRepository gameInstanceRepository, IGameFieldRepository gameFieldRepository)
    {
        this.cardRepository = cardRepository;
        this.gameInstanceRepository = gameInstanceRepository;
        this.gameFieldRepository = gameFieldRepository;
    }

    public void PlayInstance(GameCardId gameCardId, Location location, Player? player = null)
    {
        var gameCard = cardRepository.Get(gameCardId) 
                       ?? throw new InvalidOperationException($"Could not find card {gameCardId}.");
        if (!gameCard.CardData.CardType.HasFlag(CardTypes.Digimon) &&
            !gameCard.CardData.CardType.HasFlag(CardTypes.Tamer))
        {
            throw new InvalidOperationException($"Cannot play instance for {gameCard.CardData.CardType}.");
        }
        
        var gameInstance = gameInstanceRepository.Create(gameCardId);
        gameFieldRepository.AddInstance(
            player: player ?? gameFieldRepository.GetCardController(gameCardId)
                ?? throw new InvalidOperationException("Could not find controller for new instance."),
            instanceId: gameInstance.FieldIdentifier,
            location: location);
    }
}