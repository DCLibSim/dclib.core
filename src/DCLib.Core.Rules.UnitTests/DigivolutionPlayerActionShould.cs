namespace DCLib.Core.Rules.UnitTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using NSubstitute;

public class DigivolutionPlayerActionShould
{
    [Fact]
    public async Task IncludeDigivolveActionWhenCharacterCanDigivolveInMain()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;

        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(new Player(0), 10);

        // Create base Digimon (a character that can digivolve into)
        var baseCard = new Card { SetId = "BT1-001", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, Cost = 2 };
        var baseCardId = cardService.CreateToken(new Player(0), baseCard, Location.BattleArea | Location.TopCard);
        var characterId = setup.GetRequiredService<IGameCharacterRepository>().Create(baseCardId).CharacterIdentifier;

        // Create digivolution card with digivolution conditions
        var digivolutionCard = new Card { SetId = "BT1-002", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 2, Cost = 1 };
        var digivolutionCardId = cardService.CreateToken(new Player(0), digivolutionCard, Location.Hand);

        // Register digivolution condition ability on the card
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Continuous);
        abilityService.SetEvent(digivolveAbilityId, TriggerEvent.None);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        // Always returns true for the digivolution condition
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        // Dummy target condition that returns true
        abilityService.SetTarget(digivolveAbilityId, (_, _, targetCharacterId, _, _) => targetCharacterId == characterId);
        // Value returns cost (e.g., 1)
        abilityService.SetValue(digivolveAbilityId, abilityId => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Mock the choice to select the digivolve action
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(x => 
            {
                var actions = (IEnumerable<IGameStateAction>)x[1];
                return Task.FromResult(actions.FirstOrDefault(a => a is DigivolveCardAction) ?? actions.First());
            });

        // Mock being in the Main Phase, after [Start of Main] already activated.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act
        await puzzleHandler.HandleAsync();

        // Assert - verify that ChooseOpenGameStateAction was called with at least one DigivolveCardAction
        await mockGameMessageService.Received(1).ChooseOpenGameStateAction(
            Arg.Any<Player>(),
            Arg.Is<IEnumerable<IGameStateAction>>(actions => 
                actions.Any(a => a is DigivolveCardAction)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenNoDigivolutionCondition()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;

        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(new Player(0), 10);

        // Create base Digimon (a character that cannot digivolve - no conditions)
        var baseCard = new Card { SetId = "BT1-003", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 3, Cost = 2 };
        var baseCardId = cardService.CreateToken(new Player(0), baseCard, Location.BattleArea | Location.TopCard);
        setup.GetRequiredService<IGameCharacterRepository>().Create(baseCardId);

        // No digivolution cards available

        // Mock the choice to select any action
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(((IEnumerable<IGameStateAction>)x[1]).FirstOrDefault() ?? new PlayCardAction(new GameCardId())));

        // Mock being in the Main Phase, after [Start of Main] already activated.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act
        await puzzleHandler.HandleAsync();

        // Assert - verify that no DigivolveCardAction is in the available actions
        await mockGameMessageService.Received(1).ChooseOpenGameStateAction(
            Arg.Any<Player>(),
            Arg.Is<IEnumerable<IGameStateAction>>(actions => 
                !actions.Any(a => a is DigivolveCardAction)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenNoMatchingTarget()
    {
        
    }

    [Fact]
    public async Task IncludeMultipleDigivolveActionsForMultipleCharacters()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;

        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        // Initialize duel
        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(new Player(0), 10);

        // Create two base Digimons in battle area
        var baseCard1 = new Card { SetId = "BT1-004", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 4, Cost = 2 };
        var baseCardId1 = cardService.CreateToken(new Player(0), baseCard1, Location.BattleArea | Location.TopCard);
        characterRepository.Create(baseCardId1);

        var baseCard2 = new Card { SetId = "BT1-005", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 5, Cost = 2 };
        var baseCardId2 = cardService.CreateToken(new Player(0), baseCard2, Location.BattleArea | Location.TopCard);
        characterRepository.Create(baseCardId2);

        // Create two digivolution cards with digivolution conditions
        var digivolutionCard1 = new Card { SetId = "BT1-006", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 6, Cost = 1 };
        var digivolutionCardId1 = cardService.CreateToken(new Player(0), digivolutionCard1, Location.Hand);

        var digivolutionCard2 = new Card { SetId = "BT1-007", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 7, Cost = 1 };
        var digivolutionCardId2 = cardService.CreateToken(new Player(0), digivolutionCard2, Location.Hand);

        // Register digivolution condition abilities
        foreach (var cardId in new[] { digivolutionCardId1, digivolutionCardId2 })
        {
            var digivolveAbilityId = abilityService.CreateAbility(cardId);
            abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Continuous);
            abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
            abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
            abilityService.SetTarget(digivolveAbilityId, (_, _, _, _, _) => true);
            abilityService.SetValue(digivolveAbilityId, abilityId => 1);
            abilityService.RegisterAbility(digivolveAbilityId, cardId);
        }

        // Mock the choice to select the first digivolve action
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(x => 
            {
                var actions = (IEnumerable<IGameStateAction>)x[1];
                return Task.FromResult(actions.FirstOrDefault(a => a is DigivolveCardAction) ?? actions.First());
            });

        // Mock being in the Main Phase, after [Start of Main] already activated.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act
        await puzzleHandler.HandleAsync();

        // Assert - verify that at least 2 DigivolveCardAction options are available
        await mockGameMessageService.Received(1).ChooseOpenGameStateAction(
            Arg.Any<Player>(),
            Arg.Is<IEnumerable<IGameStateAction>>(actions => 
                actions.Count(a => a is DigivolveCardAction) >= 2),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenInsufficientMemory()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var mockGameMessageService = setup.MockGameMessageService;
        var puzzleHandler = setup.PuzzleHandler;

        var cardService = setup.GetRequiredService<ICardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        // Initialize duel with low memory
        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(new Player(0), 0); // No memory available

        // Create base Digimon
        var baseCard = new Card { SetId = "BT1-008", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 8, Cost = 2 };
        var baseCardId = cardService.CreateToken(new Player(0), baseCard, Location.BattleArea | Location.TopCard);
        setup.GetRequiredService<IGameCharacterRepository>().Create(baseCardId);

        // Create digivolution card that costs memory to digivolve
        var digivolutionCard = new Card { SetId = "BT1-009", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 9, Cost = 1 };
        var digivolutionCardId = cardService.CreateToken(new Player(0), digivolutionCard, Location.Hand);

        // Register digivolution condition ability that requires memory
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Continuous);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, _, _, _) => true);
        abilityService.SetValue(digivolveAbilityId, abilityId => 5); // Costs 5 memory
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Mock the choice
        mockGameMessageService.ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(((IEnumerable<IGameStateAction>)x[1]).FirstOrDefault() ?? new PlayCardAction(new GameCardId())));

        // Mock being in the Main Phase, after [Start of Main] already activated.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act
        await puzzleHandler.HandleAsync();

        // Assert - verify that no DigivolveCardAction is available due to insufficient memory
        await mockGameMessageService.Received(1).ChooseOpenGameStateAction(
            Arg.Any<Player>(),
            Arg.Is<IEnumerable<IGameStateAction>>(actions => 
                !actions.Any(a => a is DigivolveCardAction)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SelectDigivolutionConditionForMultipleOnSameCharacterAndCard()
    {
        
    }
}
