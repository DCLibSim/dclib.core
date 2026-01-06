namespace DCLib.Core.Services.GameStateService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Repositories.GameCardRepository;
using DCLib.Core.Repositories.GameFieldRepository;
using DCLib.Core.Repositories.GameInstanceRepository;
using DCLib.Core.Repositories.GameStateRepository;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.AbilityService.Models;

/// <summary>
/// Defines the rules and the actions performable by effects on the game state,
/// and not related to a specific card or instance.
/// </summary>
/// <remarks>
/// Would bundle up actions related to the game field and the game state.
/// </remarks>
internal sealed class GameStateService
{
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameInstanceRepository gameInstanceRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly AbilityService abilityService;

    public GameStateService(IGameCardRepository gameCardRepository,
        IGameInstanceRepository gameInstanceRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        AbilityService abilityService)
    {
        this.gameCardRepository = gameCardRepository;
        this.gameInstanceRepository = gameInstanceRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.abilityService = abilityService;
    }

    public int PlayCards(IEnumerable<GameCardId> gameCardIds, Player reasonPlayer, Player playToField, bool? ignoreMemoryCost = false)
    {
        var reasonAbility = abilityService.GetCurrentActivatingAbility();
        var successfulPlays = 0;
        var targets = new List<GameInstanceId>();

        var gameCards = gameCardIds.Select(cId => gameCardRepository.Get(cId) ?? throw new InvalidOperationException($"Could not find card for {cId}."));
        var totalMemoryCost = ignoreMemoryCost == true ? 0 : gameCards.Sum(c => c.CardData.Cost);

        // Trigger immediate effects.

        // Resolve immediate effects.

        // Perform DigiXros and/or Assembly to reduce play cost.

        // Pay memory cost.
        gameStateRepository.AddMemory(reasonPlayer, -Math.Max(0, totalMemoryCost));

        // Create new field instances.
        foreach (var gameCard in gameCards)
        {
            var instance = gameInstanceRepository.Create(gameCard.FieldId);
            gameFieldRepository.AddInstance(reasonPlayer, instance.FieldIdentifier, Location.BattleArea);

            // Increment the cards played by this action.
            targets.Add(instance.FieldIdentifier);
            successfulPlays++;
        }

        // Trigger on play abilities.
        abilityService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Played,
            ReasonAbility = reasonAbility,
            ReasonPlayer = reasonAbility is null ? reasonPlayer : null, // If the reason ability is populated let the ability service determine the reason player.
            TargetPlayer = playToField,
            TargetCards = gameCardIds,
            TargetInstances = targets,
        });

        return successfulPlays;
    }
}
