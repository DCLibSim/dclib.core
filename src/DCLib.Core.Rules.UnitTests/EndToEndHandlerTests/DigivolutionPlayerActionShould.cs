namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.Services;
using DCLib.Core.Rules.Services.Ability;
using DCLib.Core.Rules.StateServices;
using NSubstitute;
using QueryServices.Field;
using Xunit;

public class DigivolutionPlayerActionShould
{
    [Fact]
    public async Task IncludeDigivolveActionWhenCharacterCanDigivolveInMain()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);
        var initialMemory = gameStateRepository.GetMemory(player);

        // Create base Digimon in Battle Area
        var baseCard = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            DP = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with digivolution conditions
        var digivolutionCard = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // Register digivolution condition ability with memory cost
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Procedure);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, character, _, _) => character == baseCharacterId);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 2); // Costs 2 memory
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Mock GameMessageService to return the DigivolveCardAction
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                var digivolveAction = actions.OfType<ProcedureCardAction>().FirstOrDefault();
                return digivolveAction ?? actions.First();
            });

        // Advance to Main phase so digivolution action is available
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act - Process through HandleAsync which will choose and execute the DigivolveCardAction
        await puzzleHandler.HandleAsync();

        // Assert - Memory was deducted
        var finalMemory = gameStateRepository.GetMemory(player);
        Assert.True(finalMemory < initialMemory, $"Memory should decrease after digivolution. Before: {initialMemory}, After: {finalMemory}");

        // Assert - Digivolution card is no longer in hand
        var cardsInHand = gameFieldRepository.GetCardsInHand(player);
        Assert.DoesNotContain(digivolutionCardId, cardsInHand);
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenNoDigivolutionCondition()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon (without digivolution ability)
        var baseCard = new Card
        {
            SetId = "BT1-003",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 3,
            PlayCost = 2,
            DP = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card (but don't register digivolution ability - this card can't digivolve)
        var digivolutionCard = new Card
        {
            SetId = "BT1-004",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 4,
            PlayCost = 1,
            DP = 1000,
        };
        puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // Mock GameMessageService to just take first action (end turn or pass)
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.First();
            });

        // Act - Process through HandleAsync
        await puzzleHandler.HandleAsync();

        // Assert
        var availableActions = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(availableActions, a => a is ProcedureCardAction);
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenNoMatchingTarget()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon
        var baseCard = new Card
        {
            SetId = "BT1-008",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 8,
            PlayCost = 2,
            DP = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card
        var digivolutionCard = new Card
        {
            SetId = "BT1-009",
            CardType = CardTypes.Digimon,
            Colour = Colour.Blue,
            CardName = 9,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // Register digivolution ability with a target condition that never matches
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Procedure);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, _, _, _) => false); // Target condition always fails
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Mock GameMessageService to just take first action (end turn or pass)
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.First();
            });

        // Act - Process through HandleAsync
        await puzzleHandler.HandleAsync();

        // Assert
        var availableActions = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(availableActions, a => a is ProcedureCardAction);
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenCharacterHasCannotDigivolveEffect()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var playerActionService = setup.GetRequiredService<PlayerActionService>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);
        gameStateRepository.GetMemory(player);

        // Create base Digimon in Battle Area
        var baseCard = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            DP = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with digivolution conditions
        var digivolutionCard = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // Register digivolution condition ability with memory cost
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Procedure);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, character, _, _) => character == baseCharacterId);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 2); // Costs 2 memory
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        var cannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _) => 1); // Applies "Cannot Digivolve" effect
        abilityService.RegisterAbility(cannotDigivolveId, baseCharacterId);

        // Mock GameMessageService to return the DigivolveCardAction
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                var digivolveAction = actions.OfType<ProcedureCardAction>().FirstOrDefault();
                return digivolveAction ?? actions.First();
            });

        // Advance to Main phase so digivolution action is available
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act - Process through HandleAsync which will choose and execute the DigivolveCardAction
        await puzzleHandler.HandleAsync();

        // Assert
        var availableActions = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(availableActions, a => a is ProcedureCardAction);
    }

    [Fact]
    public async Task IncludeMultipleDigivolveActionsForMultipleCharacters()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 20);
        var initialMemory = gameStateRepository.GetMemory(player);

        // Create two base Digimons in Battle Area
        var baseCard1 = new Card
        {
            SetId = "BT1-004",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 4,
            PlayCost = 2,
            DP = 2000,
        };
        var baseCardId1 = puzzleHandler.AddCardToLocation(player, baseCard1, Location.BattleArea | Location.TopCard);
        var baseCharacterId1 = puzzleHandler.CreateCharacterOnField(player, baseCardId1, Location.BattleArea);

        var baseCard2 = new Card
        {
            SetId = "BT1-005",
            CardType = CardTypes.Digimon,
            Colour = Colour.Blue,
            CardName = 5,
            PlayCost = 2,
            DP = 2000,
        };
        var baseCardId2 = puzzleHandler.AddCardToLocation(player, baseCard2, Location.BattleArea | Location.TopCard);
        var baseCharacterId2 = puzzleHandler.CreateCharacterOnField(player, baseCardId2, Location.BattleArea);

        // Create two digivolution cards
        var digivolutionCard1 = new Card
        {
            SetId = "BT1-006",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 6,
            PlayCost = 1,
            DP = 2000,
        };
        var digivolutionCardId1 = puzzleHandler.AddCardToLocation(player, digivolutionCard1, Location.Hand);

        var digivolutionCard2 = new Card
        {
            SetId = "BT1-007",
            CardType = CardTypes.Digimon,
            Colour = Colour.Blue,
            CardName = 7,
            PlayCost = 1,
            DP = 2000,
        };
        var digivolutionCardId2 = puzzleHandler.AddCardToLocation(player, digivolutionCard2, Location.Hand);

        // Register digivolution condition abilities - each targets a specific character
        var abilityId1 = abilityService.CreateAbility(digivolutionCardId1);
        abilityService.SetAbilityType(abilityId1, AbilityType.Procedure);
        abilityService.SetEffect(abilityId1, AppliedEffect.Digivolve);
        abilityService.SetCondition(abilityId1, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(abilityId1, (_, _, character, _, _) => character == baseCharacterId1);
        abilityService.SetValue(abilityId1, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(abilityId1, digivolutionCardId1);

        var abilityId2 = abilityService.CreateAbility(digivolutionCardId2);
        abilityService.SetAbilityType(abilityId2, AbilityType.Procedure);
        abilityService.SetEffect(abilityId2, AppliedEffect.Digivolve);
        abilityService.SetCondition(abilityId2, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(abilityId2, (_, _, character, _, _) => character == baseCharacterId2);
        abilityService.SetValue(abilityId2, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(abilityId2, digivolutionCardId2);

        // Mock GameMessageService to return the first DigivolveCardAction
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                var digivolveAction = actions.OfType<ProcedureCardAction>().FirstOrDefault();
                return digivolveAction ?? actions.First();
            });

        // Advance to Main phase so digivolution actions are available
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act - Process through HandleAsync to execute first digivolution
        await puzzleHandler.HandleAsync();

        // Assert - First digivolution succeeded, card removed from hand
        var cardsInHandAfterFirst = gameFieldRepository.GetCardsInHand(player);
        Assert.DoesNotContain(digivolutionCardId1, cardsInHandAfterFirst);

        // Act - Process through HandleAsync to execute second digivolution
        await puzzleHandler.HandleAsync();

        // Assert - Second digivolution succeeded, card removed from hand
        var cardsInHandAfterSecond = gameFieldRepository.GetCardsInHand(player);
        Assert.DoesNotContain(digivolutionCardId2, cardsInHandAfterSecond);

        // Assert - Memory was deducted for both digivolutions
        var finalMemory = gameStateRepository.GetMemory(player);
        Assert.True(finalMemory < initialMemory, $"Memory should decrease after digivolutions. Before: {initialMemory}, After: {finalMemory}");
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenInsufficientMemory()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        // Initialize duel with insufficient memory
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, -10); // Below the minimum threshold of -10

        // Create base Digimon
        var baseCard = new Card
        {
            SetId = "BT1-008",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 8,
            PlayCost = 2,
            DP = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card that costs memory to digivolve
        var digivolutionCard = new Card
        {
            SetId = "BT1-009",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 9,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // Register digivolution condition ability that requires memory
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Procedure);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, _, _, _) => true);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 5); // Costs 5 memory
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Mock GameMessageService to just take first action (end turn or pass)
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.First();
            });

        // Act - Process through HandleAsync
        await puzzleHandler.HandleAsync();

        // Act - Check available actions to verify DigivolveCardAction is not present
        var availableActions = await playerActionService.GetOpenGameActions(player);

        // Assert - verify that no DigivolveCardAction is available due to insufficient memory
        Assert.DoesNotContain(availableActions, a => a is ProcedureCardAction);
    }

    [Fact]
    public async Task SelectDigivolutionConditionForMultipleOnSameCharacterAndCard()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityStackService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);
        var initialMemory = gameStateRepository.GetMemory(player);

        // Create base Digimon
        var baseCard = new Card
        {
            SetId = "BT1-010",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 10,
            PlayCost = 2,
            DP = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with two digivolution conditions
        var digivolutionCard = new Card
        {
            SetId = "BT1-011",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 11,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // First digivolution condition - costs 1 memory, targets baseCharacter
        var digivolveAbility1 = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbility1, AbilityType.Procedure);
        abilityService.SetEffect(digivolveAbility1, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbility1, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbility1, (_, _, character, _, _) => character == baseCharacterId);
        abilityService.SetValue(digivolveAbility1, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbility1, digivolutionCardId);

        // Second digivolution condition - costs 3 memory, targets baseCharacter
        var digivolveAbility2 = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbility2, AbilityType.Procedure);
        abilityService.SetEffect(digivolveAbility2, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbility2, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbility2, (_, _, character, _, _) => character == baseCharacterId);
        abilityService.SetValue(digivolveAbility2, (_, _, _, _, _) => 3);
        abilityService.RegisterAbility(digivolveAbility2, digivolutionCardId);

        // Create "When Digivolving" ability to verify it gets triggered
        var whenDigivolvingAbility = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(whenDigivolvingAbility, AbilityType.Triggered);
        abilityService.SetEvent(whenDigivolvingAbility, TriggerEvent.Digivolved);
        abilityService.SetAbilityTypeModifier(whenDigivolvingAbility, AbilityTypeModifier.Character);
        abilityService.SetCondition(whenDigivolvingAbility, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(whenDigivolvingAbility, (_, _, _, _, _, _, _) => { });
        abilityService.RegisterAbility(whenDigivolvingAbility, digivolutionCardId);

        var inheritedWhenDigivolvingAbility = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(inheritedWhenDigivolvingAbility, AbilityType.Triggered);
        abilityService.SetEvent(inheritedWhenDigivolvingAbility, TriggerEvent.Digivolved);
        abilityService.SetAbilityTypeModifier(inheritedWhenDigivolvingAbility, AbilityTypeModifier.Inherited);
        abilityService.SetCondition(inheritedWhenDigivolvingAbility, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(inheritedWhenDigivolvingAbility, (_, _, _, _, _, _, _) => { });
        abilityService.RegisterAbility(inheritedWhenDigivolvingAbility, baseCardId);

        var untriggeredInheritedWhenDigivolvingAbility = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(untriggeredInheritedWhenDigivolvingAbility, AbilityType.Triggered);
        abilityService.SetEvent(untriggeredInheritedWhenDigivolvingAbility, TriggerEvent.Digivolved);
        abilityService.SetAbilityTypeModifier(untriggeredInheritedWhenDigivolvingAbility, AbilityTypeModifier.Inherited);
        abilityService.SetCondition(untriggeredInheritedWhenDigivolvingAbility, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(untriggeredInheritedWhenDigivolvingAbility, (_, _, _, _, _, _, _) => { });
        abilityService.RegisterAbility(untriggeredInheritedWhenDigivolvingAbility, digivolutionCardId);

        // Mock GameMessageService to return first DigivolveCardAction and first digivolution condition
        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var abilities = callInfo.ArgAt<IEnumerable<AbilityId>>(1);
                return Task.FromResult<AbilityId?>(abilities.FirstOrDefault());
            });

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                var digivolveActions = actions.OfType<ProcedureCardAction>().FirstOrDefault();
                return digivolveActions ?? actions.First();
            });

        // Advance to Main phase so digivolution action is available
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act - Process through HandleAsync to execute the digivolution with the first condition
        await puzzleHandler.HandleAsync();

        // Assert - First digivolution condition was selected and used
        var finalMemory = gameStateRepository.GetMemory(player);
        var expectedMemory = initialMemory - 1;
        Assert.Equal(expectedMemory, finalMemory);

        // Assert - "When Digivolving" ability was triggered and added to the ability stack
        var (_, triggeredAbilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Contains(whenDigivolvingAbility, triggeredAbilities.Select(ability => ability.AbilityIdentifier));
        Assert.Contains(inheritedWhenDigivolvingAbility, triggeredAbilities.Select(ability => ability.AbilityIdentifier));
        Assert.DoesNotContain(untriggeredInheritedWhenDigivolvingAbility, triggeredAbilities.Select(ability => ability.AbilityIdentifier));
    }

    [Fact]
    public void DiagnosticCheckCardIsDigivolveable()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var digivolutionService = setup.GetRequiredService<IDigivolutionService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var gameCardRepository = setup.GetRequiredService<IGameCardRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create card
        var card = new Card
        {
            SetId = "DIAG1",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 99,
            PlayCost = 1,
            DP = 1000,
        };
        var cardId = puzzleHandler.AddCardToLocation(player, card, Location.Hand);

        // Check WITHOUT ability
        var gameCard = gameCardRepository.Get(cardId)!;
        var isDigivolveable1 = digivolutionService.CardIsDigivolveable(gameCard);
        Assert.False(isDigivolveable1, "Card should NOT be digivolveable without ability");

        // Register ability
        var abilityId = abilityService.CreateAbility(cardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Procedure);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(abilityId, (_, _, _, _, _) => true);
        abilityService.SetValue(abilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(abilityId, cardId);

        // Check WITH ability
        var isDigivolveable2 = digivolutionService.CardIsDigivolveable(gameCard);
        Assert.True(isDigivolveable2, "Card should be digivolveable after registering ability");

        // Check that we can find the digivolution conditions
        var conditions = digivolutionService.GetDigivolutionConditions(gameCard, Reason.None);
        Assert.True(conditions.Count > 0, $"Should find at least 1 condition, found {conditions.Count}");
    }

    [Fact]
    public void DiagnosticCheckGetMatchingCardsAndCharacters()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var queryFieldService = setup.GetRequiredService<QueryFieldService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var digivolutionService = setup.GetRequiredService<IDigivolutionService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon in Battle Area
        var baseCard = new Card
        {
            SetId = "DIAG-BASE",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 97,
            PlayCost = 2,
            DP = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with digivolution ability
        var digivolutionCard = new Card
        {
            SetId = "DIAG-DIGI",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 98,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        var abilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Procedure);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(abilityId, (_, _, _, _, _) => true);
        abilityService.SetValue(abilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(abilityId, digivolutionCardId);

        // Test GetMatchingCards with CardIsDigivolveable filter
        var cardsCanDigivolve = queryFieldService.GetMatchingCards(
            filter: c => digivolutionService.CardIsDigivolveable(c),
            referencePlayer: player,
            locationSelf: Location.Hand,
            locationOpponent: Location.Unknown,
            exclude: null);
        var cardsCount = cardsCanDigivolve.Count();
        Assert.True(cardsCount > 0, $"Should find at least 1 digivolveable card in Hand, found {cardsCount}");

        // Test GetMatchingCharacters  
        var charactersCanDigivolve = queryFieldService.GetMatchingCharacters(
            filter: _ => true, // Just find any character
            referencePlayer: player,
            locationSelf: Location.BattleArea | Location.BreedingArea,
            locationOpponent: Location.Unknown,
            exclude: null);
        var charactersCount = charactersCanDigivolve.Count();
        Assert.True(charactersCount > 0, $"Should find at least 1 character in BattleArea, found {charactersCount}");
    }
}