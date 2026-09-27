namespace DCLib.Core.Rules.Repositories.GameCardRepository;

using System.Collections.Generic;
using Abstractions.Models;
using Abstractions.Types;
using DCLib.Core.Data;

internal sealed class GameCardRepository : IGameCardRepository
{
    private readonly Dictionary<GameCardId, GameCard> cards = new();
    
    public GameCard Add(Card card, Player owner)
    {
        var gameCard = new GameCard(card, owner);
        cards.Add(gameCard.GlobalId, gameCard);
        return gameCard;
    }

    public GameCard? Get(GameCardId cardId)
    {
        return cards.GetValueOrDefault(cardId);
    }

    public IEnumerable<GameCard> GetValues(params GameCardId[] cardIds)
    {
        foreach (var id in cardIds)
        {
            if (!cards.TryGetValue(id, out var card))
            {
                continue;
            }
            
            yield return card;
        }
    }

    public bool Remove(GameCardId cardId)
    {
        return cards.Remove(cardId);
    }
}