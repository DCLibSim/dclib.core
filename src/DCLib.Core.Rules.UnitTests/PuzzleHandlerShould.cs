namespace DCLib.Core.Rules.UnitTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.ServiceCollectionExtensions;
using DCLib.Core.Rules.Services;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

public class PuzzleHandlerShould
{
    [Fact]
    public async Task TriggerGabumonOnPlayEffectWhenPlayed()
    {
        // Arrange
        var services = new ServiceCollection();
        services.RegisterGameRepositories();
        // Register real services - AbilityService must be registered as singleton for both interfaces
        services.AddSingleton<AbilityService>();
        services.AddSingleton<IAbilityService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<IAbilityStackService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<GameStateService>();
        services.AddSingleton<ITurnService, TurnService>();
        services.AddSingleton<PlayerActionService>();
        services.AddSingleton<ICardService, CardService>();
        // Mock the message service
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        services.AddSingleton(mockGameMessageService);

        var serviceProvider = services.BuildServiceProvider();

        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);

        var gameStateService = serviceProvider.GetRequiredService<GameStateService>();
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        var abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        gameStateService.SetMemory(10);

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
        var services = new ServiceCollection();
        services.RegisterGameRepositories();
        services.AddSingleton<AbilityService>();
        services.AddSingleton<IAbilityService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<IAbilityStackService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<GameStateService>();
        services.AddSingleton<ITurnService, TurnService>();
        services.AddSingleton<PlayerActionService>();
        services.AddSingleton<ICardService, CardService>();
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        services.AddSingleton(mockGameMessageService);

        var serviceProvider = services.BuildServiceProvider();
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var gameStateService = serviceProvider.GetRequiredService<GameStateService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        gameStateService.SetMemory(10); // Set memory high to avoid turn end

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
    public async Task TriggerTurnStartEventCorrectly()
    {
        // Arrange
        var services = new ServiceCollection();
        services.RegisterGameRepositories();
        services.AddSingleton<AbilityService>();
        services.AddSingleton<IAbilityService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<IAbilityStackService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<GameStateService>();
        services.AddSingleton<ITurnService, TurnService>();
        services.AddSingleton<PlayerActionService>();
        services.AddSingleton<ICardService, CardService>();
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        services.AddSingleton(mockGameMessageService);

        var serviceProvider = services.BuildServiceProvider();
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var gameStateService = serviceProvider.GetRequiredService<GameStateService>();
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        var abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        gameStateService.SetMemory(10);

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
        var services = new ServiceCollection();
        services.RegisterGameRepositories();
        services.AddSingleton<AbilityService>();
        services.AddSingleton<IAbilityService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<IAbilityStackService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<GameStateService>();
        services.AddSingleton<ITurnService, TurnService>();
        services.AddSingleton<PlayerActionService>();
        services.AddSingleton<ICardService, CardService>();
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        services.AddSingleton(mockGameMessageService);

        var serviceProvider = services.BuildServiceProvider();
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var gameStateService = serviceProvider.GetRequiredService<GameStateService>();
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        var abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        gameStateService.SetMemory(10);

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
        // Phase: Unsuspend, Step 1 (triggered abilities)
        await puzzleHandler.HandleAsync();
        // Phase: Unsuspend, Step 2
        await puzzleHandler.HandleAsync();
        // Phase: Draw, Step 0
        await puzzleHandler.HandleAsync();

        // Phase: Draw, Step 0 - should trigger DrawStart event
        var (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Draw, phase);
        Assert.Equal(0, step);

        await puzzleHandler.HandleAsync();

        // Verify that DrawStart ability is in the triggered abilities
        var (_, abilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Contains(abilityId, abilities);
    }

    [Fact]
    public async Task TriggerMainStartEventCorrectly()
    {
        // Arrange
        var services = new ServiceCollection();
        services.RegisterGameRepositories();
        services.AddSingleton<AbilityService>();
        services.AddSingleton<IAbilityService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<IAbilityStackService>(sp => sp.GetRequiredService<AbilityService>());
        services.AddSingleton<GameStateService>();
        services.AddSingleton<ITurnService, TurnService>();
        services.AddSingleton<PlayerActionService>();
        services.AddSingleton<ICardService, CardService>();
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        services.AddSingleton(mockGameMessageService);

        var serviceProvider = services.BuildServiceProvider();
        var puzzleHandler = new PuzzleHandler(serviceProvider, serviceProvider.GetRequiredService<IAbilityService>(), mockGameMessageService);
        var gameStateService = serviceProvider.GetRequiredService<GameStateService>();
        var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
        var abilityStackService = serviceProvider.GetRequiredService<IAbilityStackService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        gameStateService.SetMemory(10);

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
        for (var i = 0; i < 14; i++)
        {
            await puzzleHandler.HandleAsync();
        }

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
}
