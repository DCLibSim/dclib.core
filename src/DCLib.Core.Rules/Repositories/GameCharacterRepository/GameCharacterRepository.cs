namespace DCLib.Core.Rules.Repositories.GameCharacterRepository;

using Abstractions.Models;
using Abstractions.Types;

internal sealed class GameCharacterRepository : IGameCharacterRepository
{
    private readonly Dictionary<GameCharacterId, GameCharacter> characters = new();

    private readonly Dictionary<GameCardId, GameCharacterId> cardCharacterMap = new();

    public bool AddTopCard(GameCharacterId gameCharacterId, GameCardId newTop, bool allowSharedCard = false)
    {
        var character = characters.GetValueOrDefault(gameCharacterId);
        if (character is null)
        {
            return false;
        }

        character.DigivolutionCards.Insert(0, character.TopCard);
        character.TopCard = newTop;
        cardCharacterMap.Add(newTop, gameCharacterId);
        return true;
    }

    public bool AddBottomDigivolutionCard(GameCharacterId gameCharacterId, GameCardId cardId, bool allowSharedCard = false)
    {
        var character = characters.GetValueOrDefault(gameCharacterId);
        if (character is null)
        {
            return false;
        }

        character.DigivolutionCards.Add(cardId);
        cardCharacterMap.Add(cardId, gameCharacterId);
        return true;
    }

    public bool AddTopDigivolutionCard(GameCharacterId gameCharacterId, GameCardId cardId)
    {
        var character = characters.GetValueOrDefault(gameCharacterId);
        if (character is null)
        {
            return false;
        }

        character.DigivolutionCards.Insert(0, cardId);
        cardCharacterMap.Add(cardId, gameCharacterId);
        return true;
    }

    public bool AddDigivolutionCard(GameCharacterId gameCharacterId, GameCardId cardId, int index)
    {
        var character = characters.GetValueOrDefault(gameCharacterId);
        if (character is null)
        {
            return false;
        }

        if (index < 0 || index > character.DigivolutionCards.Count)
        {
            character.DigivolutionCards.Add(cardId);
        }
        else
        {
            character.DigivolutionCards.Insert(index, cardId);
        }

        cardCharacterMap.Add(cardId, gameCharacterId);
        return true;
    }

    public bool AddLinkedCard(GameCharacterId characterId, GameCardId cardId, bool allowSharedCard = false)
    {
        var character = characters.GetValueOrDefault(characterId);
        if (character is null)
        {
            return false;
        }
        
        character.LinkedCards.Add(cardId);
        cardCharacterMap.Add(cardId, characterId);
        return true;
    }
    
    public GameCharacter Create(GameCardId topCardId)
    {
        var character = new GameCharacter { TopCard = topCardId, Suspended = Position.Unsuspended };

        characters.Add(character.Id, character);
        cardCharacterMap.Add(topCardId, character.Id);
        return character;
    }

    public GameCharacter CreateProvisional(GameCardId topCardId)
    {
        var character = new GameCharacter { TopCard = topCardId, Suspended = Position.Unsuspended };

        characters.Add(character.Id, character);
        cardCharacterMap.TryAdd(topCardId, character.Id);
        return character;
    }

    public void ClaimTopCard(GameCharacterId characterId)
    {
        if (characters.TryGetValue(characterId, out var character))
        {
            cardCharacterMap[character.TopCard] = characterId;
        }
    }

    public GameCharacter? Get(GameCharacterId characterId)
    {
        return characters.GetValueOrDefault(characterId);
    }

    public IEnumerable<GameCharacter> GetAll()
    {
        return characters.Values;
    }

    public IEnumerable<GameCardId>? GetAllCardsInCharacter(GameCharacterId characterId)
    {
        var character = characters.GetValueOrDefault(characterId);
        return character is not null ? [character.TopCard, .. character.DigivolutionCards, .. character.LinkedCards] : null;
    }

    public IEnumerable<GameCardId>? GetDigivolutionCards(GameCharacterId characterId)
    {
        var character = characters.GetValueOrDefault(characterId);
        return character?.LinkedCards;
    }

    public GameCharacter? GetCharacterFromCard(GameCardId cardId)
    {
        if (!cardCharacterMap.TryGetValue(cardId, out var characterId))
        {
            return null;
        }
        
        return characters.GetValueOrDefault(characterId); 
    }

    public IReadOnlyList<GameCardId>? GetLinkedCards(GameCharacterId characterId)
    {
        var character = characters.GetValueOrDefault(characterId);
        return character?.LinkedCards;
    }

    public GameCardId? GetTopCard(GameCharacterId gameCharacterId)
    {
        return characters.GetValueOrDefault(gameCharacterId)?.TopCard;
    }

    public IEnumerable<GameCharacter> GetValues(params GameCharacterId[] characterIds)
    {
        foreach (var id in characterIds)
        {
            if (!characters.TryGetValue(id, out var character))
            {
                continue;
            }

            yield return character;
        }
    }

    public bool Remove(GameCharacterId characterId)
    {
        var character = characters.GetValueOrDefault(characterId);
        if (character is null)
        {
            return false;
        }

        // Remove cards from the character map. A card this character once held may belong to another character by now.
        foreach (var cardId in character.AllCards)
        {
            if (cardCharacterMap.GetValueOrDefault(cardId) == characterId)
            {
                cardCharacterMap.Remove(cardId);
            }
        }
        
        return characters.Remove(characterId);
    }

    public IReadOnlyList<GameCardId>? RemoveTopDigivolutionCards(GameCharacterId characterId, int count)
    {
        var character = characters.GetValueOrDefault(characterId);
        if (character is null)
        {
            return null;
        }
        
        var removedCards = new List<GameCardId>();
        for (var i = 0; i < count; i++)
        {
            if (character.DigivolutionCards.Count == 0)
            {
                break;
            }
            
            var cardToRemove = character.DigivolutionCards[0]; 
            removedCards.Add(cardToRemove);
            character.DigivolutionCards.RemoveAt(0);
            cardCharacterMap.Remove(cardToRemove);
        }

        return removedCards;
    }

    public IReadOnlyList<GameCardId>? RemoveBottomDigivolutionCards(GameCharacterId characterId, int count)
    {
        var character = characters.GetValueOrDefault(characterId);
        if (character is null)
        {
            return null;
        }

        var removedCards = new List<GameCardId>();
        for (var i = 0; i < count; i++)
        {
            if (character.DigivolutionCards.Count == 0)
            {
                break;
            }
            
            var lastIndex = character.DigivolutionCards.Count - 1;
            var cardToRemove = character.DigivolutionCards[lastIndex];
            removedCards.Add(cardToRemove);
            character.DigivolutionCards.RemoveAt(lastIndex);
            cardCharacterMap.Remove(cardToRemove);
        }

        return removedCards;
    }

    public bool? RemoveDigivolutionCard(GameCharacterId characterId, GameCardId cardId)
    {
        var character = characters.GetValueOrDefault(characterId);
        cardCharacterMap.Remove(cardId);
        return character?.DigivolutionCards.Remove(cardId);
    }

    public bool? RemoveLinkedCard(GameCharacterId characterId, GameCardId cardId)
    {
        var character = characters.GetValueOrDefault(characterId);
        cardCharacterMap.Remove(cardId);
        return character?.LinkedCards.Remove(cardId);
    }

    public GameCardId? RemoveTopCard(GameCharacterId characterId)
    {
        var character = characters.GetValueOrDefault(characterId);
        if (character is null || character.DigivolutionCards.Count == 0)
        {
            return null;
        }

        var cardToRemove = character.TopCard;
        cardCharacterMap.Remove(cardToRemove);
        character.TopCard = character.DigivolutionCards[0];
        character.DigivolutionCards.RemoveAt(0);
        return cardToRemove;
    }

    public bool SetSuspended(GameCharacterId characterId, Position suspended)
    {
        var character = characters.GetValueOrDefault(characterId);
        if (character is null || character.Suspended == suspended)
        {
            return false;
        }
        
        character.Suspended = suspended;
        return true;
    }

    public bool SetTurnPlayed(GameCharacterId characterId, int? turnPlayed)
    {
        var character = characters.GetValueOrDefault(characterId);
        if (character is null || character.TurnPlayed == turnPlayed)
        {
            return false;
        }

        character.TurnPlayed = turnPlayed;
        return true;
    }
}