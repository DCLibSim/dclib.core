namespace DCLib.Core;

using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Interfaces.GameMessageService;
using DCLib.Core.Interfaces.GameMessageService.Types;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.PlayerActionService;
using Microsoft.Extensions.DependencyInjection;

public sealed class GameHandler
{
    private readonly AbilityService abilityService;
    private readonly PlayerActionService playerActionService;
    private readonly IGameMessageService gameMessageService;

    public GameHandler(IServiceProvider serviceProvider, IGameMessageService gameMessageService)
    {
        this.abilityService = serviceProvider.GetRequiredService<AbilityService>();
        this.playerActionService = serviceProvider.GetRequiredService<PlayerActionService>();
        this.gameMessageService = gameMessageService;
    }

    public async Task HandleAsync(CancellationToken cancellationToken)
    {
        var (player, abilitiesToActivate) = abilityService.GetTriggeredAbilitiesToActivate();
        if (abilitiesToActivate.Any())
        {
            var chosenAbility = await gameMessageService.ChooseAbility(player, abilitiesToActivate, cancellationToken);
            abilityService.ActivateTriggeredAbility(chosenAbility);
        }

        // Get all available gameplay actions.
        var turnPlayer = new Player(0); //gameStateService.GetTurnPlayer();
        var chosenGameAction = await gameMessageService.ChooseOpenGameStateAction(turnPlayer, [], cancellationToken);
        switch (chosenGameAction)
        {
            case PlayCardAction playCardAction:
                playerActionService.PlayCard(turnPlayer, playCardAction.GameCardId);
                break;
        }
    }
}
