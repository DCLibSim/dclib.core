namespace DCLib.Core.Rules.UnitTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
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
        abilityService.SetCondition(abilityId, (ability, user, targetCards, targetCharacters, targetPlayer, triggerEvent, reasonAbility, reasonPlayer) => true);
        abilityService.SetOperation(abilityId, (ability, user, targetCards, targetCharacters, targetPlayer, reasonAbility, reasonPlayer) =>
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
        var (player, abilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Contains(abilityId, abilities);
    }
}





