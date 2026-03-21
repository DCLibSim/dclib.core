namespace DCLib.Core.Rules;

using DCLib.Core.Data;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Services;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// A game service handler for puzzles specifically.
/// </summary>
public sealed class PuzzleHandler
{
    private readonly IAbilityService abilityService;
    private readonly IAbilityStackService abilityStackService;
    private readonly GameStateService gameStateService;
    private readonly PlayerActionService playerActionService;
    private readonly IGameMessageService gameMessageService;

    private readonly List<Action> pendingActions = new();

    /// <summary>
    /// Default constructor for creating a puzzle handler.
    /// </summary>
    /// <param name="serviceProvider"></param>
    /// <param name="abilityService"></param>
    /// <param name="gameMessageService"></param>
    public PuzzleHandler(IServiceProvider serviceProvider,
        IAbilityService abilityService,
        IGameMessageService gameMessageService)
    {
        this.abilityService = abilityService;
        this.abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();
        this.gameStateService = serviceProvider.GetRequiredService<GameStateService>();
        this.playerActionService = serviceProvider.GetRequiredService<PlayerActionService>();
        this.gameMessageService = gameMessageService;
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
        var turnPlayer = gameStateService.GetTurnPlayer();
        var openGameActions = await playerActionService.GetOpenGameActions(turnPlayer);
        var chosenGameAction = await gameMessageService.ChooseOpenGameStateAction(turnPlayer, openGameActions, cancellationToken);
        switch (chosenGameAction)
        {
            case PlayCardAction playCardAction:
                playerActionService.PlayCard(turnPlayer, playCardAction.GameCardId);
                break;
        }
    }

    public void InitializeDuelPuzzle()
    {
        gameStateService.InitializePlayerFields();
        foreach (var action in pendingActions)
        {
            action();
        }
        pendingActions.Clear();
    }

    public void AddCardToLocation(Player player, Card card, Location location)
    {
        pendingActions.Add(() => gameStateService.AddCardToLocation(player, card, location));
    }

    public void CreateInstanceOnField(Player player, GameCardId topCard, Location location)
    {
        pendingActions.Add(() => gameStateService.CreateInstanceOnField(player, topCard, location));
    }

    public void SetMemory(int memory)
    {
        pendingActions.Add(() => gameStateService.SetMemory(memory));
    }
}
