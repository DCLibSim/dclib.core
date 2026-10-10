namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.Services.Ability;
using DCLib.Core.Rules.StateServices;
using NSubstitute;
using QueryServices.Abilities;
using StateServices.TriggeredAbilityStack;
using Xunit;

public class PlayCardPlayerActionShould
{
    [Fact]
    public async Task TriggerOnPlayInstanceEffectWhenPlayed()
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

        // Add card to hand
        var gabumonCard = new Card
        {
            SetId = "BT1-029",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 3,
            DP = 1000,
        };
        var gameCardId = puzzleHandler.AddCardToLocation(new Player(0), gabumonCard, Location.Hand);

        // Register the effect manually for the test
        var abilityId = abilityService.CreateAbility(gameCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Character);
        abilityService.SetEvent(abilityId, TriggerEvent.Played);
        abilityService.SetLocation(abilityId, Location.BattleArea);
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
        Assert.Contains(abilityId, abilities.Select(ability => ability.AbilityIdentifier));
    }

    [Fact]
    public async Task NotTriggerOnPlayInheritedEffectWhenPlayed()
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

        // Add card to hand
        var gabumonCard = new Card
        {
            SetId = "BT1-029",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 3,
            DP = 1000,
        };
        var gameCardId = puzzleHandler.AddCardToLocation(new Player(0), gabumonCard, Location.Hand);

        // Register the effect manually for the test
        var abilityId = abilityService.CreateAbility(gameCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Inherited);
        abilityService.SetEvent(abilityId, TriggerEvent.Played);
        abilityService.SetLocation(abilityId, Location.BattleArea);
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
        Assert.DoesNotContain(abilityId, abilities.Select(ability => ability.AbilityIdentifier));
    }

    [Fact]
    public async Task InstanceAbilityHandlerIsCharacterAfterPlayingCard()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;

        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var abilityContextService = setup.GetRequiredService<IQueryAbilityService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();

        // Create a card in hand
        var card = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 3,
            DP = 1000,
        };
        var gameCardId = puzzleHandler.AddCardToLocation(new Player(0), card, Location.Hand);

        // Create an ability that is an "instance" (Character) ability registered to the card
        var abilityId = abilityService.CreateAbility(gameCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        // Set the type modifier via the repository (service abstraction does not expose modifier setter)
        abilityRepository.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Character);
        abilityService.RegisterAbility(abilityId, gameCardId);

        // Mock choice to play the card
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(new PlayCardAction(gameCardId));

        // Mock being in the Main Phase ready to play
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act
        await puzzleHandler.HandleAsync();

        // Assert
        var createdCharacter = characterRepository.GetCharacterFromCard(gameCardId);
        Assert.NotNull(createdCharacter);

        var registered = abilityRepository.GetRegisteredAbilityById(abilityId);
        Assert.NotNull(registered);

        var handler = abilityContextService.GetHandler(registered!);
        Assert.True(handler.IsCharacter, "Handler should be a character for instance-type abilities after play.");

        var handlerCharacter = handler.Match(
            cardId => characterRepository.GetCharacterFromCard(cardId)!.CharacterIdentifier,
            characterId => characterId,
            player => throw new InvalidOperationException("Unexpected player handler"));

        Assert.Equal(createdCharacter!.CharacterIdentifier, handlerCharacter);
    }
}