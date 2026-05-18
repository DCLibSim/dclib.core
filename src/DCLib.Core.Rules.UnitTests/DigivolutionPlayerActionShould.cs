namespace DCLib.Core.Rules.UnitTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.Services;
using NSubstitute;
using Xunit;

public class DigivolutionPlayerActionShould
{
    [Fact]
    public async Task IncludeDigivolveActionWhenCharacterCanDigivolveInMain()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();
        
        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon in Battle Area
        var baseCard = new Card { SetId = "BT1-001", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, Cost = 2 };
        var baseCardId = cardService.CreateToken(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with digivolution conditions
        var digivolutionCard = new Card { SetId = "BT1-002", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 2, Cost = 1 };
        var digivolutionCardId = cardService.CreateToken(player, digivolutionCard, Location.Hand);

        // Register digivolution condition ability
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Continuous);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, _, _, _) => true);
        abilityService.SetValue(digivolveAbilityId, _ => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Act
        var actions = await playerActionService.GetOpenGameActions(player);

        // Assert
        Assert.Contains(actions, a => a is DigivolveCardAction);
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenNoDigivolutionCondition()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();
        
        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon (without digivolution ability)
        var baseCard = new Card { SetId = "BT1-003", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 3, Cost = 2 };
        var baseCardId = cardService.CreateToken(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card (but don't register digivolution ability - this card can't digivolve)
        var digivolutionCard = new Card { SetId = "BT1-004", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 4, Cost = 1 };
        var digivolutionCardId = cardService.CreateToken(player, digivolutionCard, Location.Hand);

        // Act
        var actions = await playerActionService.GetOpenGameActions(player);

        // Assert
        Assert.DoesNotContain(actions, a => a is DigivolveCardAction);
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenNoMatchingTarget()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();
        
        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon
        var baseCard = new Card { SetId = "BT1-008", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 8, Cost = 2 };
        var baseCardId = cardService.CreateToken(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card
        var digivolutionCard = new Card { SetId = "BT1-009", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 9, Cost = 1 };
        var digivolutionCardId = cardService.CreateToken(player, digivolutionCard, Location.Hand);

        // Register digivolution ability with a target condition that never matches
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Continuous);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, _, _, _) => false); // Target condition always fails
        abilityService.SetValue(digivolveAbilityId, _ => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Act
        var actions = await playerActionService.GetOpenGameActions(player);

        // Assert
        Assert.DoesNotContain(actions, a => a is DigivolveCardAction);
    }

    [Fact]
    public async Task IncludeMultipleDigivolveActionsForMultipleCharacters()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();
        
        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create two base Digimons in Battle Area
        var baseCard1 = new Card { SetId = "BT1-004", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 4, Cost = 2 };
        var baseCardId1 = cardService.CreateToken(player, baseCard1, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId1, Location.BattleArea);

        var baseCard2 = new Card { SetId = "BT1-005", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 5, Cost = 2 };
        var baseCardId2 = cardService.CreateToken(player, baseCard2, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId2, Location.BattleArea);

        // Create two digivolution cards
        var digivolutionCard1 = new Card { SetId = "BT1-006", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 6, Cost = 1 };
        var digivolutionCardId1 = cardService.CreateToken(player, digivolutionCard1, Location.Hand);

        var digivolutionCard2 = new Card { SetId = "BT1-007", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 7, Cost = 1 };
        var digivolutionCardId2 = cardService.CreateToken(player, digivolutionCard2, Location.Hand);

        // Register digivolution condition abilities
        foreach (var cardId in new[] { digivolutionCardId1, digivolutionCardId2 })
        {
            var digivolveAbilityId = abilityService.CreateAbility(cardId);
            abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Continuous);
            abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
            abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
            abilityService.SetTarget(digivolveAbilityId, (_, _, _, _, _) => true);
            abilityService.SetValue(digivolveAbilityId, _ => 1);
            abilityService.RegisterAbility(digivolveAbilityId, cardId);
        }

        // Act
        var actions = await playerActionService.GetOpenGameActions(player);

        // Assert - verify at least 2 digivolve actions
        var digivolveActions = actions.OfType<DigivolveCardAction>().ToList();
        Assert.True(digivolveActions.Count >= 2);
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenInsufficientMemory()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        // Initialize duel with insufficient memory
        puzzleHandler.InitializeDuelPuzzle();
        
        var player = new Player(0);
        gameStateRepository.SetMemory(player, -10); // Below the minimum threshold of -10

        // Create base Digimon
        var baseCard = new Card { SetId = "BT1-008", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 8, Cost = 2 };
        var baseCardId = cardService.CreateToken(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card that costs memory to digivolve
        var digivolutionCard = new Card { SetId = "BT1-009", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 9, Cost = 1 };
        var digivolutionCardId = cardService.CreateToken(player, digivolutionCard, Location.Hand);

        // Register digivolution condition ability that requires memory
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Continuous);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, _, _, _) => true);
        abilityService.SetValue(digivolveAbilityId, abilityId => 5); // Costs 5 memory
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Act
        var actions = await playerActionService.GetOpenGameActions(player);

        // Assert - verify that no DigivolveCardAction is available due to insufficient memory
        Assert.DoesNotContain(actions, a => a is DigivolveCardAction);
    }

    [Fact]
    public async Task SelectDigivolutionConditionForMultipleOnSameCharacterAndCard()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();
        
        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon
        var baseCard = new Card { SetId = "BT1-010", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 10, Cost = 2 };
        var baseCardId = cardService.CreateToken(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with two digivolution conditions
        var digivolutionCard = new Card { SetId = "BT1-011", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 11, Cost = 1 };
        var digivolutionCardId = cardService.CreateToken(player, digivolutionCard, Location.Hand);

        // First digivolution condition
        var digivolveAbility1 = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbility1, AbilityType.Continuous);
        abilityService.SetEffect(digivolveAbility1, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbility1, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbility1, (_, _, _, _, _) => true);
        abilityService.SetValue(digivolveAbility1, _ => 1);
        abilityService.RegisterAbility(digivolveAbility1, digivolutionCardId);

        // Second digivolution condition
        var digivolveAbility2 = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbility2, AbilityType.Continuous);
        abilityService.SetEffect(digivolveAbility2, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbility2, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbility2, (_, _, _, _, _) => true);
        abilityService.SetValue(digivolveAbility2, _ => 3);
        abilityService.RegisterAbility(digivolveAbility2, digivolutionCardId);

        // Act
        var actions = await playerActionService.GetOpenGameActions(player);

        // Assert - verify that at least one DigivolveCardAction is returned
        Assert.Contains(actions, a => a is DigivolveCardAction);
    }

    [Fact]
    public void DiagnosticCheckCardIsDigivolveable()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create card
        var card = new Card { SetId = "DIAG1", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 99, Cost = 1 };
        var cardId = cardService.CreateToken(player, card, Location.Hand);

        // Check WITHOUT ability
        var isDigivolveable1 = cardService.CardIsDigivolveable(cardId);
        Assert.False(isDigivolveable1, "Card should NOT be digivolveable without ability");

        // Register ability
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetEffect(abilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(abilityId, (_, _, _, _, _) => true);
        abilityService.SetValue(abilityId, _ => 1);
        abilityService.RegisterAbility(abilityId, cardId);

        // Check WITH ability
        var isDigivolveable2 = cardService.CardIsDigivolveable(cardId);
        Assert.True(isDigivolveable2, "Card should be digivolveable after registering ability");

        // Check that we can find the continuous abilities
        var conditions = cardService.GetContinuousAbilitiesWithAppliedEffect(cardId, AppliedEffect.Digivolve);
        Assert.True(conditions.Count > 0, $"Should find at least 1 condition, found {conditions.Count}");
    }

    [Fact]
    public void DiagnosticCheckGetMatchingCardsAndCharacters()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateService = setup.GetRequiredService<IGameStateService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon in Battle Area
        var baseCard = new Card { SetId = "DIAG-BASE", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 97, Cost = 2 };
        var baseCardId = cardService.CreateToken(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with digivolution ability
        var digivolutionCard = new Card { SetId = "DIAG-DIGI", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 98, Cost = 1 };
        var digivolutionCardId = cardService.CreateToken(player, digivolutionCard, Location.Hand);

        var abilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetEffect(abilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(abilityId, (_, _, _, _, _) => true);
        abilityService.SetValue(abilityId, _ => 1);
        abilityService.RegisterAbility(abilityId, digivolutionCardId);

        // Test GetMatchingCards with CardIsDigivolveable filter
        var cardsCanDigivolve = gameStateService.GetMatchingCards(
            filter: (c, _) => cardService.CardIsDigivolveable(c),
            referencePlayer: player,
            locationSelf: Location.Hand,
            locationOpponent: Location.Unknown,
            exclude: null);
        var cardsCount = cardsCanDigivolve.Count();
        Assert.True(cardsCount > 0, $"Should find at least 1 digivolveable card in Hand, found {cardsCount}");

        // Test GetMatchingCharacters  
        var charactersCanDigivolve = gameStateService.GetMatchingCharacters(
            filter: (c, _) => true, // Just find any character
            referencePlayer: player,
            locationSelf: Location.BattleArea | Location.BreedingArea,
            locationOpponent: Location.Unknown,
            exclude: null);
        var charactersCount = charactersCanDigivolve.Count();
        Assert.True(charactersCount > 0, $"Should find at least 1 character in BattleArea, found {charactersCount}");
    }
}
