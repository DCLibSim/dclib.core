namespace DCLib.Core.Repositories.GameInstanceRepository;

using Game.Models;

internal sealed class GameInstanceRepository : IGameInstanceRepository
{
    private readonly Dictionary<GameInstanceId, GameInstance> instances = new();

    public bool AddTopCard(GameInstanceId gameInstanceId, GameCardId newTop)
    {
        var instance = instances.GetValueOrDefault(gameInstanceId);
        if (instance is null)
        {
            return false;
        }

        instance.DigivolutionCards.Insert(0, instance.TopCard);
        instance.TopCard = newTop;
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
        return true;
    }
    
    public GameInstance Create(GameCardId topCardId)
    {
        var instance = new GameInstance { TopCard = topCardId, Suspended = false };

        instances.Add(instance.FieldIdentifier, instance);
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

    public IReadOnlyList<GameCardId>? GetLinkedCards(GameInstanceId instanceId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        return instance?.LinkedCards;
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
            removedCards.Add(instance.DigivolutionCards[0]);
            instance.DigivolutionCards.RemoveAt(0);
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
            var lastIndex = instance.DigivolutionCards.Count - 1;
            removedCards.Add(instance.DigivolutionCards[lastIndex]);
            instance.DigivolutionCards.RemoveAt(lastIndex);
        }

        return removedCards;
    }

    public bool? RemoveDigivolutionCard(GameInstanceId instanceId, GameCardId cardId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        return instance?.DigivolutionCards.Remove(cardId);
    }

    public bool? RemoveLinkedCard(GameInstanceId instanceId, GameCardId cardId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        return instance?.LinkedCards.Remove(cardId);
    }

    public bool RemoveTopCard(GameInstanceId instanceId)
    {
        var instance = instances.GetValueOrDefault(instanceId);
        if (instance is null || instance.DigivolutionCards.Count == 0)
        {
            return false;
        }

        instance.TopCard = instance.DigivolutionCards[0];
        instance.DigivolutionCards.RemoveAt(0);
        return true;
    }

    public bool SetSuspended(GameInstanceId instanceId, bool suspended)
    {
        if (instances[instanceId].Suspended == suspended)
        {
            return false;
        }
        
        instances[instanceId].Suspended = suspended;
        return true;
    }
}