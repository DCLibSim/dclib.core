namespace DCLib.Core.Rules.UnitTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.ServiceCollectionExtensions;
using DCLib.Core.Rules.Services;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Rules.Repositories.GameStateRepository;
using Services.ServiceCollectionExtensions;

public class PuzzleHandlerShould
{
    [Fact]
    public async Task TriggerGabumonOnPlayEffectWhenPlayed()
    {
        // Arrange
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService);

        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);

        var gameStateRepository = serviceProvider.GetRequiredService<IGameStateRepository>();
        var gameStateService = serviceProvider.GetRequiredService<GameStateService>();
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        var abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        // Add card to hand
        var gabumonCard = new Card { SetId = "BT1-029", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, Cost = 3 };
        var gameCardId = gameStateService.AddCardToLocation(new Player(0), gabumonCard, Location.Hand);

        // Register the effect manually for the test
        var abilityId = abilityService.CreateAbility(gameCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, TriggerEvent.Played);
        // Set a condition that always returns true
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            // Dummy operation
        });
        // Register the ability with the card as the handler
        abilityService.RegisterAbility(abilityId, gameCardId);

        // Mock the choice to play the card
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(new PlayCardAction(gameCardId));
        
        // Mock being in the Main Phase, after [Start of Main] already activated.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act
        await puzzleHandler.HandleAsync();

        // Assert
        // Check that the ability stack has the triggered ability
        var (_, abilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Contains(abilityId, abilities);
    }

    [Fact]
    public async Task HandlePhaseTransitionsCorrectly()
    {
        // Arrange
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService);
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var gameStateService = serviceProvider.GetRequiredService<GameStateService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        // Mock ability and action choices
        mockGameMessageService.ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(((IEnumerable<AbilityId>)x[1]).FirstOrDefault()));
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(((IEnumerable<IGameStateAction>)x[1]).FirstOrDefault() ?? new PlayCardAction(new GameCardId())));

        // Act & Assert - Phase Transitions
        var (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Unsuspend, phase);
        Assert.Equal(0, step);

        // Unsuspend phase progression
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Unsuspend, phase);
        Assert.Equal(1, step);

        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Unsuspend, phase);
        Assert.Equal(2, step);

        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Draw, phase);
        Assert.Equal(0, step);

        // Draw phase progression
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Draw, phase);
        Assert.Equal(1, step);

        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Draw, phase);
        Assert.Equal(2, step);

        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Breeding, phase);
        Assert.Equal(0, step);

        // Breeding phase progression
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Breeding, phase);
        Assert.Equal(1, step);
        
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Breeding, phase);
        Assert.Equal(2, step);

        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Main, phase);
        Assert.Equal(0, step);

        // Main phase progression
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Main, phase);
        Assert.Equal(1, step);
    }

    [Fact]
    public async Task HandleTurnTransitionCorrectly()
    {
        // Arrange
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService);
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var playerService = serviceProvider.GetRequiredService<PlayerService>();
        var gameStateRepository = serviceProvider.GetRequiredService<IGameStateRepository>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        
        // Assume that player has already activated effects or played cards setting them to -1 memory during main phase.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        playerService.SetMemory(gameStateRepository.GetTurnPlayer(), -1);

        // Mock ability and action choices
        await puzzleHandler.HandleAsync();
        Assert.Equal(TurnPhase.Main, gameStateRepository.GetTurnPhase());
        Assert.True(gameStateRepository.IsTurnEnding);
        
        // Assume that some ability or effect has put the player back to 0.
        gameStateRepository.SetMemory(gameStateRepository.GetTurnPlayer(), 0);
        await puzzleHandler.HandleAsync();
        Assert.Equal(TurnPhase.Main, gameStateRepository.GetTurnPhase());
        Assert.False(gameStateRepository.IsTurnEnding);
        
        // Assume that player has performed another action to set the player back to -2.
        gameStateRepository.SetMemory(gameStateRepository.GetTurnPlayer(), -2);
        await puzzleHandler.HandleAsync();
        Assert.Equal(TurnPhase.Main, gameStateRepository.GetTurnPhase());
        Assert.True(gameStateRepository.IsTurnEnding);
        
        // Check that turn has ended as there are no effects pending activation.
        await puzzleHandler.HandleAsync();
        Assert.Equal(TurnPhase.Unsuspend, gameStateRepository.GetTurnPhase());
        Assert.Equal(new Player(1), gameStateRepository.GetTurnPlayer());
    }

    [Fact]
    public async Task HandleTurnTransitionPhaseSkipCorrectly()
    {
        // Arrange
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService);
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var playerService = serviceProvider.GetRequiredService<PlayerService>();
        var gameStateRepository = serviceProvider.GetRequiredService<IGameStateRepository>();
        
        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        
        // Assume that player has finished effects putting them back to -1 memory during unsuspend phase.
        gameStateRepository.IncrementPhaseStep();
        playerService.SetMemory(gameStateRepository.GetTurnPlayer(), -1);
        
        // Act
        await puzzleHandler.HandleAsync();
        Assert.Equal(TurnPhase.Unsuspend, gameStateRepository.GetTurnPhase());
        Assert.Equal(2, gameStateRepository.GetTurnPhaseStep());
        Assert.True(gameStateRepository.IsTurnEnding);
        Assert.Equal(new Player(0), gameStateRepository.GetTurnPlayer());
        
        // Act again, as no other effects are sending us back.
        await puzzleHandler.HandleAsync();
        Assert.Equal(TurnPhase.Unsuspend, gameStateRepository.GetTurnPhase());
        Assert.Equal(1, gameStateRepository.GetTurnPhaseStep());
        Assert.Equal(new Player(1), gameStateRepository.GetTurnPlayer());
    }

    [Fact]
    public async Task TriggerTurnStartEventCorrectly()
    {
        // Arrange
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService);
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        var abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        // Create a TurnStart ability
        var abilityId = abilityService.CreateAbility(new GameCardId());
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, TriggerEvent.TurnStart);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) => { });
        abilityService.RegisterAbility(abilityId, new Player(0));

        mockGameMessageService.ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(abilityId));

        // Act
        // First HandleAsync should add TurnStart event to cluster
        await puzzleHandler.HandleAsync();

        // Act & Assert
        // Verify that TurnStart ability is in the triggered abilities
        var (_, abilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Contains(abilityId, abilities);
    }

    [Fact]
    public async Task TriggerDrawStartEventCorrectly()
    {
        // Arrange
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService);
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var gameStateService = serviceProvider.GetRequiredService<GameStateService>();
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        var abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        // Create a DrawStart ability
        var abilityId = abilityService.CreateAbility(new GameCardId());
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, TriggerEvent.DrawStart);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) => { });
        abilityService.RegisterAbility(abilityId, new Player(0));

        mockGameMessageService.ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(abilityId));

        // Act & Assert - Progress to Draw phase
        // Phase: Unsuspend, Step 0
        await puzzleHandler.HandleAsync();
        // Phase: Unsuspend, Step 1
        await puzzleHandler.HandleAsync();
        // Phase: Unsuspend, Step 2
        await puzzleHandler.HandleAsync();
        // Phase: Draw, Step 0
        await puzzleHandler.HandleAsync();

        // Phase: Draw, Step 0 - should trigger DrawStart event
        var (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Draw, phase);
        Assert.Equal(1, step);

        // Verify that DrawStart ability is in the triggered abilities
        var (_, abilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Contains(abilityId, abilities);
        
        await puzzleHandler.HandleAsync();
    }

    [Fact]
    public async Task TriggerMainStartEventCorrectly()
    {
        // Arrange
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService);
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var gameStateRepository = serviceProvider.GetRequiredService<IGameStateRepository>();
        var gameStateService = serviceProvider.GetRequiredService<GameStateService>();
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        var abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        // Create a MainStart ability
        var abilityId = abilityService.CreateAbility(new GameCardId());
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, TriggerEvent.MainStart);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) => { });
        abilityService.RegisterAbility(abilityId, new Player(0));

        mockGameMessageService.ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(abilityId));

        // Act & Assert - Progress through phases to Main phase
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);

        // Should be at Main, Step 0
        var (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Main, phase);
        Assert.Equal(0, step);

        // Trigger MainStart
        await puzzleHandler.HandleAsync();

        // Verify that MainStart ability is in the triggered abilities
        var (_, abilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Contains(abilityId, abilities);
    }

    [Fact]
    public async Task HandleTriggerEndOfTurnCorrectly()
    {
        // Arrange
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService);
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var gameStateRepository = serviceProvider.GetRequiredService<IGameStateRepository>();
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        var abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();
        
        // Initialise Duel
        puzzleHandler.InitializeDuelPuzzle();
        
        // Set up character ability to trigger.
        var card = new Card { SetId = "BT1-029", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, Cost = 3 };
        var cardId = puzzleHandler.AddCardToLocation(new Player(0), card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(new Player(0), cardId, Location.BattleArea);
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetEvent(abilityId, TriggerEvent.TurnEnd);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.RegisterAbility(abilityId, characterId);
        abilityService.SetOperation(abilityId, ((_, _, _, _, _, _, _) => gameStateRepository.AddMemory(new Player(0), 3)));
        mockGameMessageService.ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(abilityId));
        
        // Set up memory state. 
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.SetMemory(new Player(0), -1);
        
        // Act: Start End of Turn
        await puzzleHandler.HandleAsync();
        var (player, abilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Equal(new Player(0), gameStateRepository.GetTurnPlayer());
        Assert.True(gameStateRepository.IsTurnEnding);
        Assert.Equal(new Player(0), player);
        Assert.Contains(abilityId, abilities);
        
        // Act: Choose ability to activate and resolve
        await puzzleHandler.HandleAsync();
        await mockGameMessageService.Received(1).ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<CancellationToken>());
        Assert.Equal(2, gameStateRepository.GetMemory(new Player(0)));
        
        // Act: After ability has resolved check state.
        await puzzleHandler.HandleAsync();
        Assert.Equal(new Player(0), gameStateRepository.GetTurnPlayer());
        Assert.False(gameStateRepository.IsTurnEnding);
    }

    private ServiceProvider RegisterServices(IGameMessageService? mockGameMessageService = null)
    {
        var services = new ServiceCollection();
        services.RegisterGameRepositories();
        services.RegisterGameServices();
        
        services.AddSingleton(mockGameMessageService ?? Substitute.For<IGameMessageService>());

        return services.BuildServiceProvider();
    }
}
