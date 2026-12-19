namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using GameplayServices.Turn;
using Mocking;
using NSubstitute;

public class GameStateServiceShould
{
    [Fact]
    public async Task HandlePhaseTransitionFlowCorrectly()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;

        var gameStateService = setup.GetRequiredService<ITurnService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        // Register an ability that triggers on TurnStart
        var abilityId = abilityService.CreateAbility(new GameCardId()); // dummy source
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
        abilityService.SetEvent(abilityId, TriggerEvent.TurnStart);
        // Set a condition that always returns true
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => Task.CompletedTask);
        // Register the ability with the player as handler
        abilityService.RegisterAbility(abilityId, new Player(0));
        
        
        // Register an ability that triggers on TurnStart
        var breedingPhaseId = abilityService.CreateAbility(new GameCardId()); // dummy source
        abilityService.SetAbilityType(breedingPhaseId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(breedingPhaseId, AbilityTypeModifier.Field);
        abilityService.SetEvent(breedingPhaseId, TriggerEvent.BreedingStart);
        // Set a condition that always returns true
        abilityService.SetCondition(breedingPhaseId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(breedingPhaseId, (_, _, _, _, _, _, _, _) => Task.CompletedTask);
        // Register the ability with the player as handler
        abilityService.RegisterAbility(breedingPhaseId, new Player(0));

        // Mock ability choice to return the abilityId
        mockGameMessageService.ChooseAbility(Arg.Any<Player>(), Arg.Is<IEnumerable<AbilityId>>(ids => ids.Contains(abilityId)),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult<AbilityId?>(abilityId));
        mockGameMessageService.ChooseAbility(Arg.Any<Player>(), Arg.Is<IEnumerable<AbilityId>>(ids => ids.Contains(breedingPhaseId)),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult<AbilityId?>(breedingPhaseId));

        // Mock player actions to return the first available action
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(((IEnumerable<IGameStateAction>) x[1]).FirstOrDefault() ?? new PlayCardAction(new GameCardId())));

        // Act & Assert
        // Initial phase should be Unsuspend, step 0
        var (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Unsuspend, phase);
        Assert.Equal(0, step);

        // Call HandleAsync - should do phase logic, add TurnStart to cluster, increment to step 1
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Unsuspend, phase);
        Assert.Equal(1, step);

        // Call HandleAsync - should process triggered abilities, activate the TurnStart ability
        await puzzleHandler.HandleAsync();
        await mockGameMessageService.Received().ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>());
        // Assert that the TurnStart ability was triggered
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Unsuspend, phase);
        Assert.Equal(1, step);

        // Call HandleAsync - should unsuspend characters, increment to step 2
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Unsuspend, phase);
        Assert.Equal(2, step);

        // Call HandleAsync - should advance to Draw phase, step 0
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Draw, phase);
        Assert.Equal(0, step);

        // Call HandleAsync - should trigger DrawStart, increment to step 1
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Draw, phase);
        Assert.Equal(1, step);

        // Call HandleAsync - should draw card, increment to step 2
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Draw, phase);
        Assert.Equal(2, step);

        // Call HandleAsync - should advance to Breeding phase, step 0
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Breeding, phase);
        Assert.Equal(0, step);

        // Call HandleAsync - should do phase logic, add TurnStart to cluster, increment to step 1
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Breeding, phase);
        Assert.Equal(1, step);

        // Call HandleAsync - should process triggered abilities, activate the TurnStart ability again
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Breeding, phase);
        Assert.Equal(1, step);

        // Call HandleAsync - should increment to step 2
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Breeding, phase);
        Assert.Equal(2, step);

        // Call HandleAsync - should advance to Main phase, step 0
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Main, phase);
        Assert.Equal(0, step);

        // Call HandleAsync - should trigger MainStart, increment to step 1
        await puzzleHandler.HandleAsync();
        (phase, step) = gameStateService.GetTurnPhase();
        Assert.Equal(TurnPhase.Main, phase);
        Assert.Equal(1, step);

        // In Main phase step 1, it waits for player action, but since we don't mock ChooseOpenGameStateAction, it will throw or something?
        // In the code, for Main step 1, it calls await gameMessageService.ChooseOpenGameStateAction, so we need to mock it.
        // But since the test is for phase transition, and Main phase doesn't advance automatically, perhaps stop before that.

        // Actually, the test is to ensure the flow up to Main phase is correct, and since Main phase step 1 doesn't increment, we can assert it stays at step 1.
    }
}