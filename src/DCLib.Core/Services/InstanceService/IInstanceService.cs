namespace DCLib.Core.Services.InstanceService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game;
using DCLib.Core.Game.Models;

internal interface IInstanceService
{
    public GameInstance? CreateInstance(Player targetPlayer, Location location, GameCard gameCard, GameField targetField);

    public bool DeleteInstance(GameInstanceId instanceId);

    public GameInstance? FindByCard(GameCardId cardId);

    public GameInstance? GetInstance(GameInstanceId instanceId);
}
