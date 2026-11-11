namespace DCLib.Core.Rules.DerivedQueryServices.Cards;

using Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;

internal sealed class QueryCardService : IQueryCardService
{
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;

    public QueryCardService(
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository)
    {
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.gameCardRepository = gameCardRepository;
    }
    
    public GameCard GetCardById(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)
               ?? throw new InvalidGameStateException($"Card was not found for {gameCardId}.");
    }

    public int? GetCardPlayCost(GameCard gameCard)
    {
        var playCost = gameCard.CardData.PlayCost;
        return playCost >= 0 ? playCost : null;
    }

    public int[] GetCardNames(GameCard gameCard)
    {
        var originalCardName = gameCard.CardData.CardName;

        // TODO: Check against applied effects for new names, or replaced names.
        
        return [originalCardName];
    }

    public string? GetCardSetId(GameCard gameCard)
    {
        return gameCard.CardData.SetId;
    }

    public Player GetController(GameCard gameCard)
    {
        return gameFieldRepository.GetCardController(gameCard.GlobalId)
               ?? throw new InvalidGameStateException($"Card {gameCard.GlobalId} does not have a controller.");
    }

    public bool CardIsPlayable(GameCard gameCard)
    {
        var memoryCost = gameCard.CardData.PlayCost;
        if (memoryCost < 0)
        {
            // If the card's play cost is less than 0, that means it doesn't have a play cost and can't be played.
            return false;
        }
        
        var player = gameFieldRepository.GetCardController(gameCard.GlobalId)
                     ?? throw new InvalidGameStateException($"Card {gameCard.GlobalId} does not have a controller.");
        return gameStateRepository.CanPayCost(player, memoryCost);
    }
}
