namespace DCLib.Core.Services.GameService;

using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.GameplayService;

/// <summary>
/// Defines the actions a player can do explicitly.
/// </summary>
internal sealed class GameService
{
    private readonly AbilityService abilityService;
    private readonly GameplayService gameplayService;

    public GameService(AbilityService abilityService, GameplayService gameplayService)
    {
        this.abilityService = abilityService;
        this.gameplayService = gameplayService;
    }

    public bool PlayCard(Player actionPlayer, GameCardId gameCardId)
    {
        var result = gameplayService.PlayCards([gameCardId], actionPlayer, actionPlayer);

        abilityService.AddTriggerClusterToAbilityStack();

        return result > 0;
    }
}
