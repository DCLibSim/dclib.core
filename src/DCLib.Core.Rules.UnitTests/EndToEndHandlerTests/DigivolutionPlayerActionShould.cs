namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.AppliedEffect;
using AbilityStateServices.Procedures;
using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Services.AbilityService;
using BaseQueryServices.Abilities;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using Mocking;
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
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var gameCharacterRepository = setup.GetRequiredService<IGameCharacterRepository>();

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
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with digivolution conditions
        var digivolutionCard = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // Register digivolution condition ability with memory cost
        var digivolveAbilityId = setup.CreateDigivolveAbility(
            digivolutionCardId,
            memoryCost: 2,
            target: (_, _, character, _, _) => character == baseCharacterId);

        // Advance to Main phase so digivolution action is available
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        IEnumerable<IGameStateAction>? availableActions = null;
        setup.ChooseProcedureActionOnce(actions => availableActions = actions, digivolveAbilityId);

        // Act - Process through HandleAsync which will choose and execute the DigivolveCardAction
        await puzzleHandler.HandleAsync();

        Assert.NotNull(availableActions);
        var procedureAction = Assert.Single(availableActions.OfType<ProcedureCardAction>());
        Assert.Equal(digivolveAbilityId, procedureAction.ProcedureAbilityId);
        Assert.Equal(baseCharacterId, procedureAction.GameCharacterId);

        // Assert that only the intended procedure succeeded: exact memory cost and stack state.
        var finalMemory = gameStateRepository.GetMemory(player);
        Assert.Equal(initialMemory - 2, finalMemory);
        Assert.DoesNotContain(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));
        var updatedCharacter = gameCharacterRepository.Get(baseCharacterId)!;
        Assert.Equal(digivolutionCardId, updatedCharacter.TopCard);
        Assert.Equal(baseCardId, Assert.Single(updatedCharacter.DigivolutionCards));
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenNoDigivolutionCondition()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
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
            CharacterColour = Colour.Red,
            CardName = 3,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card (but don't register digivolution ability - this card can't digivolve)
        var digivolutionCard = new Card
        {
            SetId = "BT1-004",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 4,
            PlayCost = 1,
            Dp = 1000,
        };
        puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        IEnumerable<IGameStateAction>? availableActions = null;
        setup.CaptureOpenGameStateActionsOnce(actions => availableActions = actions);

        // Act - Process through HandleAsync
        await puzzleHandler.HandleAsync();

        // Assert the handler did not offer a digivolution procedure.
        Assert.NotNull(availableActions);
        Assert.DoesNotContain(availableActions, a => a is ProcedureCardAction);
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenNoMatchingTarget()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var procedureService = setup.GetRequiredService<IProcedureService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon
        var baseCard = new Card
        {
            SetId = "BT1-008",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 8,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card
        var digivolutionCard = new Card
        {
            SetId = "BT1-009",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 9,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // Register digivolution ability with a target condition that never matches
        var digivolveAbilityId = setup.CreateDigivolveAbility(
            digivolutionCardId,
            target: (_, _, _, _, _) => false); // Target condition always fails

        var registeredAbility = queryAbilityService.GetRegisteredAbilityById(digivolveAbilityId);
        Assert.True(procedureService.IsActive(registeredAbility));
        Assert.True(procedureService.CanPayMemoryCost(registeredAbility));
        Assert.Empty(appliedEffectService.GetAppliedEffectsForCharacter(baseCharacterId, AppliedEffect.CannotDigivolve));
        Assert.False(abilityService.GetTarget(registeredAbility.AbilityIdentifier)?.Invoke(
            digivolveAbilityId,
            targetCard: null,
            targetCharacter: baseCharacterId,
            targetPlayer: null,
            targetAbility: null));

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        IEnumerable<IGameStateAction>? availableActions = null;
        setup.CaptureOpenGameStateActionsOnce(actions => availableActions = actions);

        // Act - Process through HandleAsync
        await puzzleHandler.HandleAsync();

        // Assert the handler did not offer a procedure because its target condition failed.
        Assert.NotNull(availableActions);
        Assert.DoesNotContain(availableActions, a => a is ProcedureCardAction);
    }

    [Fact]
    public async Task DoNotOfferDigivolveActionWhenCharacterHasCannotDigivolveEffect()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var procedureService = setup.GetRequiredService<IProcedureService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();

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
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with digivolution conditions
        var digivolutionCard = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // Register digivolution condition ability with memory cost
        var digivolveAbilityId = setup.CreateDigivolveAbility(
            digivolutionCardId,
            memoryCost: 2,
            target: (_, _, character, _, _) => character == baseCharacterId);

        var cannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _, _) => 1); // Applies "Cannot Digivolve" effect
        abilityService.RegisterAbility(cannotDigivolveId, baseCharacterId);

        // The ability itself is otherwise eligible; CannotDigivolve is the only
        // reason its target predicate rejects this character.
        var registeredAbility = queryAbilityService.GetRegisteredAbilityById(digivolveAbilityId);
        Assert.True(procedureService.IsActive(registeredAbility));
        Assert.True(procedureService.CanPayMemoryCost(registeredAbility));
        Assert.NotEmpty(appliedEffectService.GetAppliedEffectsForCharacter(baseCharacterId, AppliedEffect.CannotDigivolve));
        Assert.False(abilityService.GetTarget(registeredAbility.AbilityIdentifier)?.Invoke(
            digivolveAbilityId,
            targetCard: null,
            targetCharacter: baseCharacterId,
            targetPlayer: null,
            targetAbility: null));

        // Advance to Main phase and verify the blocked target does not produce a procedure action.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        IEnumerable<IGameStateAction>? availableActions = null;
        setup.CaptureOpenGameStateActionsOnce(actions => availableActions = actions);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(availableActions);
        Assert.DoesNotContain(availableActions, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId);
    }

    [Fact]
    public async Task IncludeMultipleDigivolveActionsForMultipleCharacters()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var gameCharacterRepository = setup.GetRequiredService<IGameCharacterRepository>();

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
            CharacterColour = Colour.Red,
            CardName = 4,
            PlayCost = 2,
            Dp = 2000,
        };
        var baseCardId1 = puzzleHandler.AddCardToLocation(player, baseCard1, Location.BattleArea | Location.TopCard);
        var baseCharacterId1 = puzzleHandler.CreateCharacterOnField(player, baseCardId1, Location.BattleArea);

        var baseCard2 = new Card
        {
            SetId = "BT1-005",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 5,
            PlayCost = 2,
            Dp = 2000,
        };
        var baseCardId2 = puzzleHandler.AddCardToLocation(player, baseCard2, Location.BattleArea | Location.TopCard);
        var baseCharacterId2 = puzzleHandler.CreateCharacterOnField(player, baseCardId2, Location.BattleArea);

        // Create two digivolution cards
        var digivolutionCard1 = new Card
        {
            SetId = "BT1-006",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 6,
            PlayCost = 1,
            Dp = 2000,
        };
        var digivolutionCardId1 = puzzleHandler.AddCardToLocation(player, digivolutionCard1, Location.Hand);

        var digivolutionCard2 = new Card
        {
            SetId = "BT1-007",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 7,
            PlayCost = 1,
            Dp = 2000,
        };
        var digivolutionCardId2 = puzzleHandler.AddCardToLocation(player, digivolutionCard2, Location.Hand);

        // Register digivolution condition abilities - each targets a specific character
        var abilityId1 = setup.CreateDigivolveAbility(
            digivolutionCardId1,
            target: (_, _, character, _, _) => character == baseCharacterId1);

        var abilityId2 = setup.CreateDigivolveAbility(
            digivolutionCardId2,
            target: (_, _, character, _, _) => character == baseCharacterId2);

        // Advance to Main phase so digivolution actions are available
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        IEnumerable<IGameStateAction>? actionsBeforeFirstDigivolution = null;
        setup.ChooseProcedureActionOnce(actions => actionsBeforeFirstDigivolution = actions, abilityId1);

        // Act - Process through HandleAsync to execute the first specific digivolution
        await puzzleHandler.HandleAsync();

        Assert.NotNull(actionsBeforeFirstDigivolution);
        Assert.Contains(actionsBeforeFirstDigivolution, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == abilityId1
            && procedureAction.GameCharacterId == baseCharacterId1);
        Assert.Contains(actionsBeforeFirstDigivolution, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == abilityId2
            && procedureAction.GameCharacterId == baseCharacterId2);
        Assert.DoesNotContain(digivolutionCardId1, gameFieldRepository.GetCardsInHand(player));
        Assert.Contains(digivolutionCardId2, gameFieldRepository.GetCardsInHand(player));
        Assert.Equal(digivolutionCardId1, gameCharacterRepository.Get(baseCharacterId1)!.TopCard);
        Assert.Equal(baseCardId2, gameCharacterRepository.Get(baseCharacterId2)!.TopCard);

        IEnumerable<IGameStateAction>? actionsBeforeSecondDigivolution = null;
        setup.ChooseProcedureActionOnce(actions => actionsBeforeSecondDigivolution = actions, abilityId2);

        // Act - Process through HandleAsync to execute the second specific digivolution
        await puzzleHandler.HandleAsync();

        Assert.NotNull(actionsBeforeSecondDigivolution);
        Assert.Contains(actionsBeforeSecondDigivolution, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == abilityId2
            && procedureAction.GameCharacterId == baseCharacterId2);
        Assert.DoesNotContain(digivolutionCardId2, gameFieldRepository.GetCardsInHand(player));
        Assert.Equal(digivolutionCardId2, gameCharacterRepository.Get(baseCharacterId2)!.TopCard);

        // Assert - Memory was deducted for both digivolutions
        var finalMemory = gameStateRepository.GetMemory(player);
        Assert.Equal(initialMemory - 2, finalMemory);
    }

    [Fact]
    public async Task NotIncludeDigivolveActionWhenInsufficientMemory()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var procedureService = setup.GetRequiredService<IProcedureService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();

        // Initialize duel with insufficient memory
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 0);

        // Create base Digimon
        var baseCard = new Card
        {
            SetId = "BT1-008",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 8,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card that costs memory to digivolve
        var digivolutionCard = new Card
        {
            SetId = "BT1-009",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 9,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // Register digivolution condition ability that requires memory
        var digivolveAbilityId = setup.CreateDigivolveAbility(digivolutionCardId, memoryCost: 11);
        var registeredAbility = queryAbilityService.GetRegisteredAbilityById(digivolveAbilityId);
        Assert.True(procedureService.IsActive(registeredAbility));
        Assert.False(procedureService.CanPayMemoryCost(registeredAbility));
        Assert.Empty(appliedEffectService.GetAppliedEffectsForCharacter(baseCharacterId, AppliedEffect.CannotDigivolve));
        Assert.True(abilityService.GetTarget(registeredAbility.AbilityIdentifier)?.Invoke(
            digivolveAbilityId,
            targetCard: null,
            targetCharacter: baseCharacterId,
            targetPlayer: null,
            targetAbility: null));

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        IEnumerable<IGameStateAction>? availableActions = null;
        setup.CaptureOpenGameStateActionsOnce(actions => availableActions = actions);

        // Act - Process through HandleAsync
        await puzzleHandler.HandleAsync();

        // Assert that the handler did not offer the procedure due to insufficient memory.
        Assert.NotNull(availableActions);
        Assert.DoesNotContain(availableActions, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId);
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
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var gameCharacterRepository = setup.GetRequiredService<IGameCharacterRepository>();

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
            CharacterColour = Colour.Red,
            CardName = 10,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with two digivolution conditions
        var digivolutionCard = new Card
        {
            SetId = "BT1-011",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 11,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        // First digivolution condition - costs 1 memory, targets baseCharacter
        var digivolveAbility1 = setup.CreateDigivolveAbility(
            digivolutionCardId,
            target: (_, _, character, _, _) => character == baseCharacterId);

        // Second digivolution condition - costs 3 memory, targets baseCharacter
        var digivolveAbility2 = setup.CreateDigivolveAbility(
            digivolutionCardId,
            memoryCost: 3,
            target: (_, _, character, _, _) => character == baseCharacterId);

        // Create "When Digivolving" ability to verify it gets triggered
        var whenDigivolvingAbility = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(whenDigivolvingAbility, AbilityType.Triggered);
        abilityService.SetEvent(whenDigivolvingAbility, TriggerEvent.Digivolved);
        abilityService.SetAbilityTypeModifier(whenDigivolvingAbility, AbilityTypeModifier.Character);
        abilityService.SetCondition(whenDigivolvingAbility, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(whenDigivolvingAbility, (_, _, _, _, _, _, _) => Task.CompletedTask);
        abilityService.RegisterAbility(whenDigivolvingAbility, digivolutionCardId);

        var inheritedWhenDigivolvingAbility = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(inheritedWhenDigivolvingAbility, AbilityType.Triggered);
        abilityService.SetEvent(inheritedWhenDigivolvingAbility, TriggerEvent.Digivolved);
        abilityService.SetAbilityTypeModifier(inheritedWhenDigivolvingAbility, AbilityTypeModifier.Inherited);
        abilityService.SetCondition(inheritedWhenDigivolvingAbility, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(inheritedWhenDigivolvingAbility, (_, _, _, _, _, _, _) => Task.CompletedTask);
        abilityService.RegisterAbility(inheritedWhenDigivolvingAbility, baseCardId);

        var untriggeredInheritedWhenDigivolvingAbility = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(untriggeredInheritedWhenDigivolvingAbility, AbilityType.Triggered);
        abilityService.SetEvent(untriggeredInheritedWhenDigivolvingAbility, TriggerEvent.Digivolved);
        abilityService.SetAbilityTypeModifier(untriggeredInheritedWhenDigivolvingAbility, AbilityTypeModifier.Inherited);
        abilityService.SetCondition(untriggeredInheritedWhenDigivolvingAbility, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(untriggeredInheritedWhenDigivolvingAbility, (_, _, _, _, _, _, _) => Task.CompletedTask);
        abilityService.RegisterAbility(untriggeredInheritedWhenDigivolvingAbility, digivolutionCardId);

        // Mock GameMessageService to return first DigivolveCardAction and first digivolution condition
        gameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var abilities = callInfo.ArgAt<IEnumerable<AbilityId>>(1);
                return Task.FromResult<AbilityId?>(abilities.FirstOrDefault());
            });

        // Advance to Main phase so digivolution action is available
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        IEnumerable<IGameStateAction>? availableActions = null;
        setup.ChooseProcedureActionOnce(actions => availableActions = actions, digivolveAbility1);

        // Act - Process through HandleAsync to execute the digivolution with the first condition
        await puzzleHandler.HandleAsync();

        Assert.NotNull(availableActions);
        Assert.Contains(availableActions, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbility1
            && procedureAction.GameCharacterId == baseCharacterId);
        Assert.Contains(availableActions, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbility2
            && procedureAction.GameCharacterId == baseCharacterId);

        // Assert - First digivolution condition was selected and used
        var finalMemory = gameStateRepository.GetMemory(player);
        var expectedMemory = initialMemory - 1;
        Assert.Equal(expectedMemory, finalMemory);
        Assert.DoesNotContain(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));
        var updatedCharacter = gameCharacterRepository.Get(baseCharacterId)!;
        Assert.Equal(digivolutionCardId, updatedCharacter.TopCard);
        Assert.Equal(baseCardId, Assert.Single(updatedCharacter.DigivolutionCards));

        // Assert - "When Digivolving" ability was triggered and added to the ability stack
        var (_, triggeredAbilities) = abilityStackService.GetTriggeredAbilitiesToActivate();
        Assert.Contains(whenDigivolvingAbility, triggeredAbilities.Select(ability => ability.AbilityIdentifier));
        Assert.Contains(inheritedWhenDigivolvingAbility, triggeredAbilities.Select(ability => ability.AbilityIdentifier));
        Assert.DoesNotContain(untriggeredInheritedWhenDigivolvingAbility, triggeredAbilities.Select(ability => ability.AbilityIdentifier));
    }

    [Fact]
    public void IncludeProcedureActionOnlyWhenCardHasProcedureAbility()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var procedureService = setup.GetRequiredService<IProcedureService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        var baseCard = new Card
        {
            SetId = "DIAG-BASE",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 98,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        var card = new Card
        {
            SetId = "DIAG1",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 99,
            PlayCost = 1,
            Dp = 1000,
        };
        var cardId = puzzleHandler.AddCardToLocation(player, card, Location.Hand);

        Assert.Empty(procedureService.GetAvailableProcedures(player));

        var abilityId = setup.CreateDigivolveAbility(
            cardId,
            target: (_, _, character, _, _) => character == baseCharacterId);

        var actions = procedureService.GetAvailableProcedures(player);
        Assert.Contains(actions, action => action.ProcedureAbilityId == abilityId && action.GameCharacterId == baseCharacterId);
    }

    [Fact]
    public void IncludeProcedureActionForEachMatchingCharacter()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var procedureService = setup.GetRequiredService<IProcedureService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

        // Create base Digimon in Battle Area
        var baseCard = new Card
        {
            SetId = "DIAG-BASE",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 97,
            PlayCost = 2,
            Dp = 1000,
        };
        var baseCardId = puzzleHandler.AddCardToLocation(player, baseCard, Location.BattleArea | Location.TopCard);
        var baseCharacterId = puzzleHandler.CreateCharacterOnField(player, baseCardId, Location.BattleArea);

        // Create digivolution card with digivolution ability
        var digivolutionCard = new Card
        {
            SetId = "DIAG-DIGI",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 98,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);

        var abilityId = setup.CreateDigivolveAbility(digivolutionCardId);

        var actions = procedureService.GetAvailableProcedures(player);
        Assert.Contains(actions, action => action.ProcedureAbilityId == abilityId && action.GameCharacterId == baseCharacterId);
    }
}