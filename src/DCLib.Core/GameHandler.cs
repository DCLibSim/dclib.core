namespace DCLib.Core;

using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.PlayerActionService;

public interface IGameMessageService
{
    public AbilityId ChooseAbility(Player player, IEnumerable<AbilityId> abilities);

    public IGameStateAction ChooseOpenGameStateAction(Player player, IEnumerable<IGameStateAction> gameStateAction);
}

public interface IGameStateAction
{
    public GameStateActionType ActionType { get; }

    public Guid Identifier { get; }
}

public sealed record PlayCardAction(GameCardId GameCardId) : IGameStateAction
{
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Play;
    public Guid Identifier { get; init; } = (Guid) GameCardId;
}

public sealed record UseCardAction(GameCardId GameCardId) : IGameStateAction
{
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Use;
    public Guid Identifier { get; init; } = (Guid) GameCardId;
}

public sealed record DigivolveCardAction(GameCardId GameCardId) : IGameStateAction
{
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Digivolve;
    public Guid Identifier { get; init; } = (Guid) GameCardId;
}

public sealed record ActivateAbilityAction(AbilityId AbilityId) : IGameStateAction
{
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Digivolve;
    public Guid Identifier { get; init; } = (Guid) AbilityId;
}

public sealed record AttackAbilityAction(GameInstanceId InstanceId) : IGameStateAction
{
    public GameStateActionType ActionType { get; init; } = GameStateActionType.Attack;
    public Guid Identifier { get; init; } = (Guid) InstanceId;
}

public enum GameStateActionType
{
    Play = 0,
    Use = 1,
    Digivolve = 2,
    Activate = 3,
    Attack = 4,
}

internal sealed class GameHandler
{
    private readonly AbilityService abilityService;
    private readonly PlayerActionService playerActionService;
    private readonly IGameMessageService gameMessageService;

    public GameHandler(AbilityService abilityService, PlayerActionService playerActionService, IGameMessageService gameMessageService)
    {
        this.abilityService = abilityService;
        this.playerActionService = playerActionService;
        this.gameMessageService = gameMessageService;
    }

    public async Task HandleAsync(CancellationToken cancellationToken)
    {
        var (player, abilitiesToActivate) = abilityService.GetTriggeredAbilitiesToActivate();
        if (abilitiesToActivate.Any())
        {
            var chosenAbility = gameMessageService.ChooseAbility(player, abilitiesToActivate);
            abilityService.ActivateTriggeredAbility(chosenAbility);
        }

        // Get all available gameplay actions.
        var turnPlayer = new Player(0); //gameStateService.GetTurnPlayer();
        var chosenGameAction = gameMessageService.ChooseOpenGameStateAction(turnPlayer, []);
        switch (chosenGameAction)
        {
            case PlayCardAction playCardAction:
                playerActionService.PlayCard(turnPlayer, playCardAction.GameCardId);
                break;
        }
    }
}
