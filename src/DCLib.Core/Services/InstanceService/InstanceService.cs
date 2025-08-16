namespace DCLib.Core.Services.InstanceService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Game.Models;

internal sealed class InstanceService : IUpdateInstanceService
{
    private readonly Dictionary<GameInstanceId, GameInstance> instanceMap = new();

    public GameInstance? CreateInstance(Player targetPlayer, Location location, GameCard gameCard, GameField targetField)
    {
        if (location is not Location.BreedingArea and not Location.BattleArea)
        {
            return null;
        }

        if (location == Location.BreedingArea && targetField.BreedingArea is not null)
        {
            return null;
        }

        gameCard.CardLocation = location;
        var instance = new GameInstance
        {
            Controller = targetPlayer,
            FieldIdentifier = new GameInstanceId(),
            Location = location,
            TopCard = gameCard
        };

        instanceMap[instance.FieldIdentifier] = instance;

        if (location == Location.BattleArea)
        {
            targetField.BattleArea.Add(instance.FieldIdentifier);
        }
        else
        {
            targetField.BreedingArea = instance.FieldIdentifier;
        }

        return instance;
    }

    public bool DeleteInstance(GameInstanceId instanceId)
    {
        return instanceMap.Remove(instanceId);
    }

    public GameInstance? FindByCard(GameCardId cardId)
    {
        return instanceMap.Values.FirstOrDefault(inst => inst.IsStackContains(cardId));
    }

    public GameInstance? GetInstance(GameInstanceId instanceId)
    {
        return instanceMap.GetValueOrDefault(instanceId);
    }
}
