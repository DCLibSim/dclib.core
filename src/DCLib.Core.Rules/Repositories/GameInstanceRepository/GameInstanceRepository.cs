namespace DCLib.Core.Rules.Repositories.GameInstanceRepository;

using Abstractions.Models;
using Abstractions.Types;

internal sealed class GameInstanceRepository : IGameInstanceRepository
{
    private readonly Dictionary<GameInstanceId, GameInstance> instances = new();

    private readonly Dictionary<GameCardId, GameInstanceId> cardInstanceMap = new();

    public bool AddTopCard(GameInstanceId gameInstanceId, GameCardId newTop)
    {
        var instance = instances.GetValueOrDefault(gameInstanceId);
        if (instance is null)
        {
            return false;
        }

        instance.DigivolutionCards.Insert(0, instance.TopCard);
        instance.TopCard = newTop;
        cardInstanceMap.Add(newTop, gameInstanceId);
        return true;
    }

    public bool AddBottomDigivolutionCard(GameInstanceId gameInstanceId, GameCardId cardId)
    {
        var instance = instances.GetValueOrDefault(gameInstanceId);
        if (instance is null)
        {
            return false;
        }

        instance.DigivolutionCards.Add(cardId);
        cardInstanceMap.Add(cardId, gameInstanceId);
        return true;
    }

    public bool AddTopDigivolutionCard(GameInstanceId gameInstanceId, GameCardId cardId)
    {
        var instance = instances.GetValueOrDefault(gameInstanceId);
        if (instance is null)
        {
            return false;
        }

        instance.DigivolutionCards.Insert(0, cardId);
        cardInstanceMap.Add(cardId, gameInstanceId);
        return true;
    }

    public bool AddLinkedCard(GameInstanceId instanceId, GameCardId cardId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        if (instance is null || instance.LinkedCards.Count >= instance.MaximumLinkedCards)
        {
            return false;
        }
        
        instance.LinkedCards.Add(cardId);
        cardInstanceMap.Add(cardId, instanceId);
        return true;
    }
    
    public GameInstance Create(GameCardId topCardId)
    {
        var instance = new GameInstance { TopCard = topCardId, Suspended = Position.Unsuspended };

        instances.Add(instance.FieldIdentifier, instance);
        cardInstanceMap.Add(topCardId, instance.FieldIdentifier);
        return instance;
    }

    public GameInstance? Get(GameInstanceId instanceId)
    {
        return instances.GetValueOrDefault(instanceId);
    }

    public IEnumerable<GameInstance> GetAll()
    {
        return instances.Values;
    }

    public IEnumerable<GameCardId>? GetAllCardsInInstance(GameInstanceId instanceId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        return instance is not null ? [instance.TopCard, .. instance.DigivolutionCards, .. instance.LinkedCards] : null;
    }

    public IEnumerable<GameCardId>? GetDigivolutionCards(GameInstanceId instanceId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        return instance?.LinkedCards;
    }

    public GameInstance? GetInstanceFromCard(GameCardId cardId)
    {
        if (!cardInstanceMap.TryGetValue(cardId, out var instanceId))
        {
            return null;
        }
        
        return instances.GetValueOrDefault(instanceId); 
    }

    public IReadOnlyList<GameCardId>? GetLinkedCards(GameInstanceId instanceId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        return instance?.LinkedCards;
    }

    public GameCardId? GetTopCard(GameInstanceId gameInstanceId)
    {
        return instances.GetValueOrDefault(gameInstanceId)?.TopCard;
    }

    public IEnumerable<GameInstance> GetValues(params GameInstanceId[] instanceIds)
    {
        foreach (var id in instanceIds)
        {
            if (!instances.TryGetValue(id, out var instance))
            {
                continue;
            }

            yield return instance;
        }
    }

    public bool Remove(GameInstanceId instanceId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        if (instance is null)
        {
            return false;
        }

        // Remove cards from the instance map.
        cardInstanceMap.Remove(instance.TopCard);
        foreach (var cardId in instance.DigivolutionCards.Concat(instance.LinkedCards))
        {
            cardInstanceMap.Remove(cardId);
        }
        
        return instances.Remove(instanceId);
    }

    public IReadOnlyList<GameCardId>? RemoveTopDigivolutionCards(GameInstanceId instanceId, int count)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        if (instance is null)
        {
            return null;
        }
        
        var removedCards = new List<GameCardId>();
        for (var i = 0; i < count; i++)
        {
            if (instance.DigivolutionCards.Count == 0)
            {
                break;
            }
            
            var cardToRemove = instance.DigivolutionCards[0]; 
            removedCards.Add(cardToRemove);
            instance.DigivolutionCards.RemoveAt(0);
            cardInstanceMap.Remove(cardToRemove);
        }

        return removedCards;
    }

    public IReadOnlyList<GameCardId>? RemoveBottomDigivolutionCards(GameInstanceId instanceId, int count)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        if (instance is null)
        {
            return null;
        }

        var removedCards = new List<GameCardId>();
        for (var i = 0; i < count; i++)
        {
            if (instance.DigivolutionCards.Count == 0)
            {
                break;
            }
            
            var lastIndex = instance.DigivolutionCards.Count - 1;
            var cardToRemove = instance.DigivolutionCards[lastIndex];
            removedCards.Add(cardToRemove);
            instance.DigivolutionCards.RemoveAt(lastIndex);
            cardInstanceMap.Remove(cardToRemove);
        }

        return removedCards;
    }

    public bool? RemoveDigivolutionCard(GameInstanceId instanceId, GameCardId cardId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        cardInstanceMap.Remove(cardId);
        return instance?.DigivolutionCards.Remove(cardId);
    }

    public bool? RemoveLinkedCard(GameInstanceId instanceId, GameCardId cardId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        cardInstanceMap.Remove(cardId);
        return instance?.LinkedCards.Remove(cardId);
    }

    public GameCardId? RemoveTopCard(GameInstanceId instanceId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        if (instance is null || instance.DigivolutionCards.Count == 0)
        {
            return null;
        }

        var cardToRemove = instance.TopCard;
        cardInstanceMap.Remove(cardToRemove);
        instance.TopCard = instance.DigivolutionCards[0];
        instance.DigivolutionCards.RemoveAt(0);
        return cardToRemove;
    }

    public bool SetSuspended(GameInstanceId instanceId, Position suspended)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        if (instance is null || instance.Suspended == suspended)
        {
            return false;
        }
        
        instance.Suspended = suspended;
        return true;
    }
}