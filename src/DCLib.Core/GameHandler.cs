namespace DCLib.Core;

using DCLib.Core.Game.Types;
using DCLib.Core.Interfaces.GameMessageService;
using DCLib.Core.Interfaces.GameMessageService.Types;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.PlayerActionService;
using Microsoft.Extensions.DependencyInjection;

public sealed class GameHandler
{
    private readonly IAbilityService abilityService;
    private readonly IAbilityStackService abilityStackService;
    private readonly PlayerActionService playerActionService;
    private readonly IGameMessageService gameMessageService;

    public GameHandler(IServiceProvider serviceProvider,
        IAbilityService abilityService,
        IGameMessageService gameMessageService)
    {
        this.abilityService = abilityService;
        this.abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();
        this.playerActionService = serviceProvider.GetRequiredService<PlayerActionService>();
        this.gameMessageService = gameMessageService;
    }

    public async Task HandleAsync(CancellationToken cancellationToken)
    {
        var (player, abilitiesToActivate) = abilityStackService.GetTriggeredAbilitiesToActivate();
        if (abilitiesToActivate.Any())
        {
            var chosenAbility = await gameMessageService.ChooseAbility(player, abilitiesToActivate, cancellationToken);
            abilityStackService.ActivateTriggeredAbility(chosenAbility);
        }

        // Get all available gameplay actions.
        var turnPlayer = new Player(0); //gameStateService.GetTurnPlayer();
        var openGameActions = await playerActionService.GetOpenGameActions(player);
        var chosenGameAction = await gameMessageService.ChooseOpenGameStateAction(turnPlayer, openGameActions, cancellationToken);
        switch (chosenGameAction)
        {
            case PlayCardAction playCardAction:
                playerActionService.PlayCard(turnPlayer, playCardAction.GameCardId);
                break;
        }
    }
}
