namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Services.AbilityService;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using Mocking;
using NSubstitute;
using Xunit;

public class PassTurnShould
{
    [Fact]
    public async Task PassingTurnAddsTurnEndTriggeredAbilities()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        // Create a character with an end of turn ability
        var card = new Card
        {
            SetId = "BT1-029",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 3,
            Dp = 2000,
        };
        var cardId = puzzleHandler.AddCardToLocation(new Player(0), card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), cardId, Location.BattleArea);

        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetEvent(abilityId, TriggerEvent.TurnEnd);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) => Task.CompletedTask);
        abilityService.RegisterAbility(abilityId, characterId);

        // Mock choice to pass the turn
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(new PassTurnAction());

        // Ensure we are in Main phase and ready to take an action
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Arrange chooser for triggered abilities
        mockGameMessageService.ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult<AbilityId?>(abilityId));

        var turnPlayer = gameStateRepository.GetTurnPlayer();

        // Act - first HandleAsync will execute the PassTurnAction (set memory to -3)
        await puzzleHandler.HandleAsync();

        // Act - second HandleAsync should begin the turn ending step and add triggered abilities to the activation stack
        await puzzleHandler.HandleAsync();

        // Assert - the triggered ability should be present
        var (_, abilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Contains(abilityId, abilities.Select(ability => ability.AbilityIdentifier));

        // Act - resolve the triggered ability (choose + activate)
        await puzzleHandler.HandleAsync();

        // Act - run the handler to progress turn end and eventually end the turn
        // Call multiple times to ensure state machine progresses to new turn
        await puzzleHandler.HandleAsync();
        await puzzleHandler.HandleAsync();

        // Assert - the turn should have ended and handed over to next player
        Assert.Equal(-3, gameStateRepository.GetMemory(turnPlayer));
        Assert.Equal(Player.InvertPlayer(turnPlayer), gameStateRepository.GetTurnPlayer());
        Assert.False(gameStateRepository.IsTurnEnding);
    }

    [Fact]
    public async Task PassingTurnResetsAbilitiesAtEndOfTurn()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var card = new Card
        {
            SetId = "BT1-029",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 3,
            Dp = 2000,
        };
        var cardId = puzzleHandler.AddCardToLocation(new Player(0), card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), cardId, Location.BattleArea);
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityRepository.SetResetInformation(abilityId, new(ResetEvent.TurnEnd, 0));
        abilityService.RegisterAbility(abilityId, characterId);

        mockGameMessageService.ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(new PassTurnAction());

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        Assert.NotNull(abilityRepository.GetRegisteredAbilityById(abilityId));

        await puzzleHandler.HandleAsync();
        await puzzleHandler.HandleAsync();
        await puzzleHandler.HandleAsync();

        Assert.Null(abilityRepository.GetRegisteredAbilityById(abilityId));
    }

    [Fact]
    public async Task PassingTurnThenResolvingEndOfTurnAbilityCanCancelTurnEndIfMemoryRestored()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        setup.GetRequiredService<ITriggeredAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        // Create a character with an end of turn ability that restores memory
        var card = new Card
        {
            SetId = "BT1-100",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Green,
            CardName = 100,
            PlayCost = 3,
            Dp = 2000,
        };
        var cardId = puzzleHandler.AddCardToLocation(new Player(0), card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), cardId, Location.BattleArea);

        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetEvent(abilityId, TriggerEvent.TurnEnd);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
        // Operation restores memory by 3 (turn was passed -> memory -3, add 3 -> 0)
        abilityService.SetOperation(abilityId, (id, player, targetCards, targetChars, targetPlayer, triggerEvent, reasonAbility) =>
        {
            // Add memory back to the player
            var repo = setup.GetRequiredService<IGameStateRepository>();
            repo.AddMemory(new Player(0), 3);
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(abilityId, characterId);

        // Mock chooser to pick PassTurnAction and to choose the triggered ability when required
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(new PassTurnAction());
        mockGameMessageService.ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult<AbilityId?>(abilityId));

        // Ensure we are in Main phase and ready to take an action
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        var turnPlayer = gameStateRepository.GetTurnPlayer();

        // Act - pass the turn
        await puzzleHandler.HandleAsync();

        // Act - begin turn ending step and add triggered abilities
        await puzzleHandler.HandleAsync();

        // Act - resolve the triggered ability (should restore memory)
        await puzzleHandler.HandleAsync();

        // Verify memory was restored to >= 0
        var mem = gameStateRepository.GetMemory(new Player(0));
        Assert.True(mem >= 0, $"Memory should have been restored by ability, current: {mem}");

        // Act - next HandleAsync run should detect memory > turnEndCondition and cancel the turn ending step
        await puzzleHandler.HandleAsync();

        // Assert - turn ending should be cancelled
        Assert.False(gameStateRepository.IsTurnEnding);

        // Assert - turn should NOT have handed over to next player
        Assert.Equal(turnPlayer, gameStateRepository.GetTurnPlayer());
    }
}