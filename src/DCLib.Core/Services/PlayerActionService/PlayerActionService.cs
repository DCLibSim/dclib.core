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
    private readonly IAbilityService abilityService;
    private readonly IAbilityStackService abilityStackService;
    private readonly GameStateService gameplayService;

    public PlayerActionService(IAbilityService abilityService, IAbilityStackService abilityStackService, GameStateService gameplayService)
    {
        this.abilityService = abilityService;
        this.abilityStackService = abilityStackService;
        this.gameplayService = gameplayService;
    }

    public bool ActivateAbility(AbilityId abilityId)
    {
        // Check if it's an immediate ability that can be activated in the immediate trigger cluster.

        // Activate the ability.
        return abilityService.ActivateAbility(abilityId);
    }

    public bool ActivateTriggeredAbility(AbilityId abilityId)
    {
        return abilityStackService.ActivateTriggeredAbility(abilityId);
    }

    public IEnumerable<AbilityId> GetAbilitiesToActivate()
    {
        return abilityStackService.GetTriggeredAbilitiesToActivate().Abilities;
    }

    public bool PlayCard(Player actionPlayer, GameCardId gameCardId)
    {
        var result = gameplayService.PlayCards([gameCardId], actionPlayer, actionPlayer);

        abilityStackService.AddTriggerClusterToAbilityStack();

        return result > 0;
    }
}
