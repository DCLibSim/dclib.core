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
    private readonly List<GameCardId> addedCardIds = new();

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

    /// <summary>
    /// Handles the main game loop, processing triggered abilities and player actions asynchronously.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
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

    /// <summary>
    /// Initializes the duel puzzle by setting up player fields and executing pending actions.
    /// </summary>
    public void InitializeDuelPuzzle()
    {
        gameStateService.InitializePlayerFields();
        foreach (var action in pendingActions)
        {
            action();
        }
        
        pendingActions.Clear();
    }

    /// <summary>
    /// Adds a card to a specific location on the field as a pending action.
    /// </summary>
    /// <param name="player">The player adding the card.</param>
    /// <param name="card">The card to add.</param>
    /// <param name="location">The location to add the card to.</param>
    /// <returns>An action that returns the GameCardId when executed during InitializeDuelPuzzle.</returns>
    public GameCardId? AddCardToLocation(Player player, Card card, Location location)
    {
        GameCardId? result = null;
        pendingActions.Add(() => result = gameStateService.AddCardToLocation(player, card, location));
        return result;
    }

    /// <param name="player">The player creating the character.</param>
    /// <param name="topCard">The top card of the character.</param>
    /// <param name="location">The location to create the character at.</param>
    public void CreateCharacterOnField(Player player, GameCardId topCard, Location location)
    {
        pendingActions.Add(() => gameStateService.CreateCharacterOnField(player, topCard, location));
    }

    /// <summary>
    /// Sets the memory value as a pending action.
    /// </summary>
    /// <param name="memory">The memory value to set.</param>
    public void SetMemory(int memory)
    {
        pendingActions.Add(() => gameStateService.SetMemory(memory));
    }
}
