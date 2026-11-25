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
    
    public IEnumerable<CardFieldId> CheckActiveFieldIds(IEnumerable<CardFieldId> fieldIds)
    {
        return fieldIds.Where(x => cards.Values.Any(y => y.FieldId == x));
    }

    public GameCard? Get(GameCardId cardId)
    {
        return cards.GetValueOrDefault(cardId);
    }

    public GameCard? GetFromFieldId(CardFieldId fieldId)
    {
        return cards.Values.FirstOrDefault(x => x.FieldId == fieldId);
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

    public bool ResetFieldId(GameCardId cardId)
    {
        var card = cards.GetValueOrDefault(cardId);
        card?.FieldId = new CardFieldId();
        return card is not null;
    }

    public bool SetFaceUp(GameCardId cardId, bool isFaceUp)
    {
        var card = cards.GetValueOrDefault(cardId);
        card?.IsFaceup = isFaceUp;
        return card is not null;
    }
}