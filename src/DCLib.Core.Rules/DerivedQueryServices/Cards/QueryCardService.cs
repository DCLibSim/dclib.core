namespace DCLib.Core.Rules.DerivedQueryServices.Cards;

using Abstractions.Exceptions;
using Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;

internal sealed class QueryCardService : IQueryCardService
{
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;

    public QueryCardService(
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository)
    {
        this.gameFieldRepository = gameFieldRepository;
        this.gameCardRepository = gameCardRepository;
    }
    
    public bool CardIsPlayable(GameCard gameCard)
    {
        // A card with a negative play cost has no play cost, so it can never be played.
        // Whether the player can pay is not checked here because the memory cost can still be reduced (or replaced) by the time it is paid.
        return gameCard.CardData.PlayCost >= 0;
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

    public int? GetCardUseCost(GameCard gameCard)
    {
        var useCost = gameCard.CardData.UseCost;
        return useCost >= 0 ? useCost : null;
    }

    public Colour GetColour(GameCard gameCard)
    {
        var originalColour = gameCard.CardData.CharacterColour | gameCard.CardData.OptionColour;
        return originalColour;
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
}
