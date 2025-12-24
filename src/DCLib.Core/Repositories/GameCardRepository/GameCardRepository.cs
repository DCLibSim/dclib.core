namespace DCLib.Core.Repositories.GameCardRepository;

using System.Collections.Generic;
using Data;
using Data.Types;
using Game.Models;

internal sealed class GameCardRepository : IGameCardRepository
{
    private readonly Dictionary<GameCardId, GameCard> cards = new();
    
    public void Add(Card card, Player owner)
    {
        var gameCard = new GameCard(card, owner);
        cards[gameCard.FieldId] = gameCard;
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