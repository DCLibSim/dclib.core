namespace DCLib.Core.Services.PlayerActionService;

using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.GameStateService;

/// <summary>
/// Defines the actions a player can do explicitly.
/// </summary>
internal sealed class PlayerActionService
{
    private readonly AbilityService abilityService;
    private readonly GameStateService gameplayService;

    public PlayerActionService(AbilityService abilityService, GameStateService gameplayService)
    {
        this.abilityService = abilityService;
        this.gameplayService = gameplayService;
    }

    public bool ActivateAbility(AbilityId abilityId)
    {
        return abilityService.ActivateAbility(abilityId);
    }

    public IEnumerable<AbilityId> GetAbilitiesToActivate()
    {

    }

    public bool PlayCard(Player actionPlayer, GameCardId gameCardId)
    {
        var result = gameplayService.PlayCards([gameCardId], actionPlayer, actionPlayer);

        abilityService.AddTriggerClusterToAbilityStack();

        return result > 0;
    }
}
