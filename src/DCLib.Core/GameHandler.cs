namespace DCLib.Core;

using System.Text;
using DCLib.Core.Game.Types;
using DCLib.Core.Interfaces.GameMessageService;
using DCLib.Core.Interfaces.GameMessageService.Types;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.GameStateService;
using DCLib.Core.Services.PlayerActionService;
using Microsoft.Extensions.DependencyInjection;

public sealed class GameHandler
{
    private readonly IAbilityService abilityService;
    private readonly IAbilityStackService abilityStackService;
    private readonly GameStateService gameStateService;
    private readonly PlayerActionService playerActionService;
    private readonly IGameMessageService gameMessageService;

    public GameHandler(IServiceProvider serviceProvider,
        IAbilityService abilityService,
        IGameMessageService gameMessageService)
    {
        this.abilityService = abilityService;
        this.abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();
        this.gameStateService = serviceProvider.GetRequiredService<GameStateService>();
        this.playerActionService = serviceProvider.GetRequiredService<PlayerActionService>();
        this.gameMessageService = gameMessageService;
    }

    public async Task SetupAsync(CancellationToken cancellationToken = default)
    {
        var players = new Player[] { 0, 1 };
        players.Select(p => ShuffleAndDraw(p, cancellationToken));

        Task ShuffleAndDraw(Player player, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            gameStateService.ShuffleDeck(player);
            gameStateService.DrawCards(player, 5);
            return Task.CompletedTask;
        }
    }

    public async Task HandleAsync(CancellationToken cancellationToken = default)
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
