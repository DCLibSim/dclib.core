namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.AppliedEffect;
using Abstractions.Services.AbilityService;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Types;
using AtomicActions.Move;
using BaseQueryServices.Abilities;
using Data;
using Data.Types;
using DerivedQueryServices.Cards;
using Mocking;
using Rules.Repositories.AbilityRepository;
using Rules.Repositories.GameCharacterRepository;
using Rules.Repositories.GameFieldRepository;
using Rules.Repositories.GameStateRepository;
using Xunit;

public class AppliedEffectsShould
{
    [Fact]
    public async Task AllowDigivolveActionAfterCannotDigivolveEffectStopsApplying()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        // Initialize game state
        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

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

        var digivolveAbilityId = setup.CreateDigivolveAbility(
            digivolutionCardId,
            target: (_, _, character, _, _) => character == baseCharacterId);

        // CannotDigivolve condition is gated on a toggle we flip mid-test, to
        // simulate the granting ability becoming inactive (e.g. its own
        // condition stops being satisfied) without needing to move any cards.
        var cannotDigivolveState = new ConditionToggle();
        var cannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(cannotDigivolveId, (_, _, _, _, _, _, _) => cannotDigivolveState.IsActive);
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(cannotDigivolveId, baseCharacterId);

        // Advance to Main phase so digivolution action would be available
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // CannotDigivolve prevents the target from producing an available procedure action.
        IEnumerable<IGameStateAction>? actionsWhileBlocked = null;
        setup.CaptureOpenGameStateActionsOnce(actions => actionsWhileBlocked = actions);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsWhileBlocked);
        Assert.DoesNotContain(actionsWhileBlocked, a => a is ProcedureCardAction da && da.ProcedureAbilityId == digivolveAbilityId);
        Assert.Contains(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));

        // Act - the ability granting CannotDigivolve stops being satisfied.
        cannotDigivolveState.IsActive = false;

        // Incrementing the phase step marks the tracked game state as changed,
        // causing applied effects to be recalculated.
        gameStateRepository.IncrementPhaseStep();
        gameStateRepository.SetMemory(player, 10);

        // The procedure is now available because the CannotDigivolve effect cleared.
        IEnumerable<IGameStateAction>? actionsAfterUnblocked = null;
        setup.ChooseProcedureActionOnce(actions => actionsAfterUnblocked = actions, digivolveAbilityId);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsAfterUnblocked);
        Assert.Contains(actionsAfterUnblocked, a => a is ProcedureCardAction da && da.ProcedureAbilityId == digivolveAbilityId);
        Assert.DoesNotContain(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));
    }

    [Fact]
    public async Task NotBlockDigivolveOnCharacterThatDoesNotHaveCannotDigivolveEffect()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 20);

        // Character A - will have CannotDigivolve applied to it.
        var cardA = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            Dp = 1000,
        };
        var cardIdA = puzzleHandler.AddCardToLocation(player, cardA, Location.BattleArea | Location.TopCard);
        var characterIdA = puzzleHandler.CreateCharacterOnField(player, cardIdA, Location.BattleArea);

        // Character B - unaffected control character.
        var cardB = new Card
        {
            SetId = "BT1-004",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 4,
            PlayCost = 2,
            Dp = 1000,
        };
        var cardIdB = puzzleHandler.AddCardToLocation(player, cardB, Location.BattleArea | Location.TopCard);
        var characterIdB = puzzleHandler.CreateCharacterOnField(player, cardIdB, Location.BattleArea);

        var digivolutionCardA = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardIdA = puzzleHandler.AddCardToLocation(player, digivolutionCardA, Location.Hand);
        var digivolveAbilityIdA = setup.CreateDigivolveAbility(
            digivolutionCardIdA,
            target: (_, _, character, _, _) => character == characterIdA);

        var digivolutionCardB = new Card
        {
            SetId = "BT1-005",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 5,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardIdB = puzzleHandler.AddCardToLocation(player, digivolutionCardB, Location.Hand);
        var digivolveAbilityIdB = setup.CreateDigivolveAbility(
            digivolutionCardIdB,
            target: (_, _, character, _, _) => character == characterIdB);

        // Only character A gets CannotDigivolve.
        var cannotDigivolveId = abilityService.CreateAbility(cardIdA);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(cannotDigivolveId, characterIdA);

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // A alone receives the effect, so its procedure is unavailable while B remains eligible.
        Assert.NotEmpty(appliedEffectService.GetAppliedEffectsForCharacter(characterIdA, AppliedEffect.CannotDigivolve));
        Assert.Empty(appliedEffectService.GetAppliedEffectsForCharacter(characterIdB, AppliedEffect.CannotDigivolve));
        IEnumerable<IGameStateAction>? availableActions = null;
        setup.ChooseProcedureActionOnce(actions => availableActions = actions, digivolveAbilityIdB);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(availableActions);
        Assert.DoesNotContain(availableActions, a => a is ProcedureCardAction da && da.ProcedureAbilityId == digivolveAbilityIdA);
        Assert.Contains(availableActions, a => a is ProcedureCardAction da && da.ProcedureAbilityId == digivolveAbilityIdB);

        Assert.Contains(digivolutionCardIdA, gameFieldRepository.GetCardsInHand(player));
        Assert.DoesNotContain(digivolutionCardIdB, gameFieldRepository.GetCardsInHand(player));
    }

    [Fact]
    public async Task KeepBlockingDigivolveWhileAnyOfMultipleCannotDigivolveSourcesRemainActive()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var gameCharacterRepository = setup.GetRequiredService<IGameCharacterRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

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
        var digivolveAbilityId = setup.CreateDigivolveAbility(
            digivolutionCardId,
            target: (_, _, character, _, _) => character == baseCharacterId);

        // Two independent sources of CannotDigivolve on the same character.
        var firstSource = new ConditionToggle();
        var firstCannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(firstCannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(firstCannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(firstCannotDigivolveId, (_, _, _, _, _, _, _) => firstSource.IsActive);
        abilityService.SetValue(firstCannotDigivolveId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(firstCannotDigivolveId, baseCharacterId);

        var secondSource = new ConditionToggle();
        var secondCannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(secondCannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(secondCannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(secondCannotDigivolveId, (_, _, _, _, _, _, _) => secondSource.IsActive);
        abilityService.SetValue(secondCannotDigivolveId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(secondCannotDigivolveId, baseCharacterId);

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        Assert.Equal(2, appliedEffectService.GetAppliedEffectsForCharacter(baseCharacterId, AppliedEffect.CannotDigivolve).Count());
        IEnumerable<IGameStateAction>? actionsWithBothSources = null;
        setup.CaptureOpenGameStateActionsOnce(actions => actionsWithBothSources = actions);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsWithBothSources);
        Assert.DoesNotContain(actionsWithBothSources, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId);
        Assert.Contains(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));

        // Act - deactivate only the first source.
        firstSource.IsActive = false;
        gameStateRepository.IncrementPhaseStep();
        gameStateRepository.SetMemory(player, 10);

        Assert.Single(appliedEffectService.GetAppliedEffectsForCharacter(baseCharacterId, AppliedEffect.CannotDigivolve));
        IEnumerable<IGameStateAction>? actionsWithOneSource = null;
        setup.CaptureOpenGameStateActionsOnce(actions => actionsWithOneSource = actions);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsWithOneSource);
        Assert.DoesNotContain(actionsWithOneSource, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId);
        Assert.Contains(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));

        // Act - deactivate the second source; now this exact digivolution should succeed.
        secondSource.IsActive = false;
        gameStateRepository.IncrementPhaseStep();
        gameStateRepository.SetMemory(player, 10);

        IEnumerable<IGameStateAction>? actionsWithNoSources = null;
        setup.ChooseProcedureActionOnce(actions => actionsWithNoSources = actions, digivolveAbilityId);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsWithNoSources);
        var offeredProcedure = Assert.Single(actionsWithNoSources.OfType<ProcedureCardAction>());
        Assert.Equal(digivolveAbilityId, offeredProcedure.ProcedureAbilityId);
        Assert.Equal(baseCharacterId, offeredProcedure.GameCharacterId);
        Assert.Empty(appliedEffectService.GetAppliedEffectsForCharacter(baseCharacterId, AppliedEffect.CannotDigivolve));
        Assert.DoesNotContain(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));
        Assert.Equal(digivolutionCardId, gameCharacterRepository.Get(baseCharacterId)!.TopCard);
    }

    [Fact]
    public async Task ResolveInterdependentContinuousAbilitiesToAFixedPointWithinASingleQuery()
    {
        // This test targets the "changes > 0 => MarkChanged + recurse" loop in
        // UpdateAppliedEffects directly. CannotDigivolve's condition here depends
        // on Block already being recorded as an active applied effect on the same
        // character - something that is only true *after* Block has been processed
        // in an earlier pass within the same update. If the recursive re-check were
        // removed, this dependency could only ever resolve on a second, separate
        // external trigger, never within the single query below.
        //
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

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
        var digivolveAbilityId = setup.CreateDigivolveAbility(
            digivolutionCardId,
            target: (_, _, character, _, _) => character == baseCharacterId);

        // Block is unconditionally active.
        var blockAbilityId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(blockAbilityId, AbilityType.Continuous);
        abilityService.SetEffect(blockAbilityId, AppliedEffect.Block);
        abilityService.SetCondition(blockAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetValue(blockAbilityId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(blockAbilityId, baseCharacterId);

        // CannotDigivolve is only active once Block has actually been applied -
        // a real dependency on the applied-effect service's own bookkeeping,
        // not just on some other condition being individually satisfied.
        var cannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(
            cannotDigivolveId,
            (_, _, _, _, _, _, _) => appliedEffectService
                .GetActiveContinuousAbilities()
                .Any(a => a.AbilityIdentifier == blockAbilityId));
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(cannotDigivolveId, baseCharacterId);

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Act - a single query. No second external trigger is given here.
        var activeAbilityIds = appliedEffectService
            .GetActiveContinuousAbilities()
            .Select(a => a.AbilityIdentifier)
            .ToList();

        // Assert - both abilities resolved active from one query, proving the
        // service kept re-checking internally until the dependency settled.
        Assert.Contains(blockAbilityId, activeAbilityIds);
        Assert.Contains(cannotDigivolveId, activeAbilityIds);

        // The continuous effect blocks the procedure action once applied.
        IEnumerable<IGameStateAction>? availableActions = null;
        setup.CaptureOpenGameStateActionsOnce(actions => availableActions = actions);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(availableActions);
        Assert.DoesNotContain(availableActions, a => a is ProcedureCardAction da && da.ProcedureAbilityId == digivolveAbilityId);
    }

    [Fact]
    public async Task AppliedEffectShouldRefreshWhenTargetCharacterLeavesTheBattleArea()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var gameCharacterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 15);

        var targetCard = new Card
        {
            SetId = "BT1-100",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 100,
            PlayCost = 2,
            Dp = 1000,
        };
        var targetCardId = puzzleHandler.AddCardToLocation(player, targetCard, Location.BattleArea | Location.TopCard);
        var targetCharacterId = puzzleHandler.CreateCharacterOnField(player, targetCardId, Location.BattleArea);

        var digivolutionCard = new Card
        {
            SetId = "BT1-150",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 150,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);
        var digivolveAbilityId = setup.CreateDigivolveAbility(
            digivolutionCardId,
            target: (_, _, character, _, _) => character == targetCharacterId);

        var cannotDigivolveId = abilityService.CreateAbility(targetCardId);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetLocation(cannotDigivolveId, Location.BattleArea);
        abilityService.SetTargetLocation(cannotDigivolveId, Location.BattleArea, Location.Unknown);
        abilityService.SetAbilityTypeModifier(cannotDigivolveId, AbilityTypeModifier.Field);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(cannotDigivolveId, (_, _, _, _, _, _, _) => true);
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(cannotDigivolveId, targetCharacterId);

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        Assert.NotEmpty(appliedEffectService.GetAppliedEffectsForCharacter(targetCharacterId, AppliedEffect.CannotDigivolve));

        IEnumerable<IGameStateAction>? actionsWhileBlocked = null;
        setup.CaptureOpenGameStateActionsOnce(actions => actionsWhileBlocked = actions);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsWhileBlocked);
        Assert.DoesNotContain(actionsWhileBlocked, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId);
        Assert.Contains(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));

        Assert.True(moveZoneService.MoveCharacterBetweenField(
            gameCharacterRepository.Get(targetCharacterId)!,
            Location.BreedingArea));

        Assert.Empty(appliedEffectService.GetAppliedEffectsForCharacter(targetCharacterId, AppliedEffect.CannotDigivolve));
        gameStateRepository.SetMemory(player, 15);
        IEnumerable<IGameStateAction>? actionsAfterLeavingBattleArea = null;
        setup.ChooseProcedureActionOnce(actions => actionsAfterLeavingBattleArea = actions, digivolveAbilityId);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsAfterLeavingBattleArea);
        Assert.Contains(actionsAfterLeavingBattleArea, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId
            && procedureAction.GameCharacterId == targetCharacterId);
        Assert.DoesNotContain(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));
        Assert.Equal(digivolutionCardId, gameCharacterRepository.Get(targetCharacterId)!.TopCard);
    }

    [Fact]
    public async Task CopyAbilitiesShouldActuallyGrantCannotDigivolveToCopiedCharacterAndRefreshWhenTargetMoves()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 20);

        var copiedSourceCard = new Card
        {
            SetId = "BT1-200",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 200,
            PlayCost = 2,
            Dp = 1000,
        };
        var copiedSourceCardId = puzzleHandler.AddCardToLocation(
            player,
            copiedSourceCard,
            Location.BattleArea | Location.TopCard);
        var copySourceCharacterId = puzzleHandler.CreateCharacterOnField(
            player,
            copiedSourceCardId,
            Location.BattleArea);

        var copySourceCard = new Card
        {
            SetId = "BT1-201",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 201,
            PlayCost = 2,
            Dp = 1000,
        };
        var copySourceCardId = puzzleHandler.AddCardToLocation(player, copySourceCard, Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(copySourceCharacterId)!,
            cardQueryService.GetCardById(copySourceCardId)));
        var copyCharacter = characterRepository.Get(copySourceCharacterId)!;
        Assert.Equal(copySourceCardId, copyCharacter.TopCard);
        Assert.Equal(copiedSourceCardId, Assert.Single(copyCharacter.DigivolutionCards));

        var copiedAbilityId = abilityService.CreateAbility(copiedSourceCardId);
        abilityService.SetAbilityType(copiedAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copiedAbilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(copiedAbilityId, Location.BattleArea);
        abilityService.SetEffect(copiedAbilityId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(copiedAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetValue(copiedAbilityId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(copiedAbilityId, copiedSourceCardId);

        var registeredCopiedAbility = abilityRepository.GetRegisteredAbilityById(copiedAbilityId)!;
        Assert.Equal(copiedSourceCardId, registeredCopiedAbility.Handler.Value);
        Assert.True(registeredCopiedAbility.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Character));

        var digivolutionCard = new Card
        {
            SetId = "BT1-202",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Green,
            CardName = 202,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);
        var digivolveAbilityId = setup.CreateDigivolveAbility(
            digivolutionCardId,
            target: (_, _, character, _, _) => character == copySourceCharacterId);

        var copyAbilitiesId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilitiesId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilitiesId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetTargetLocation(copyAbilitiesId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetLocation(copyAbilitiesId, Location.BattleArea);
        abilityService.SetEffect(copyAbilitiesId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetCondition(copyAbilitiesId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilitiesId, (_, card, _, _, _) => card == copiedSourceCardId);
        abilityService.SetValue(copyAbilitiesId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(copyAbilitiesId, copySourceCardId);

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        appliedEffectService.GetActiveContinuousAbilities();
        
        var copiedAbilities = queryAbilityService
            .GetAbilitiesRegisteredToHandler(copySourceCharacterId)
            .Where(ability => ability.Effect == AppliedEffect.CannotDigivolve && ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Inherited));
        var copiedAbility = Assert.Single(copiedAbilities);
        Assert.True(copiedAbility.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Inherited));
        Assert.Equal(copiedSourceCardId, copiedAbility.Handler.Value);

        Assert.NotEmpty(appliedEffectService.GetAppliedEffectsForCharacter(copySourceCharacterId, AppliedEffect.CannotDigivolve));

        IEnumerable<IGameStateAction>? actionsWhileBlocked = null;
        setup.CaptureOpenGameStateActionsOnce(actions => actionsWhileBlocked = actions);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsWhileBlocked);
        Assert.DoesNotContain(actionsWhileBlocked, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId);
        Assert.Contains(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));

        Assert.True(moveZoneService.MoveCharacterBetweenField(
            characterRepository.Get(copySourceCharacterId)!,
            Location.BreedingArea));
        gameStateRepository.IncrementPhaseStep();

        Assert.Empty(appliedEffectService.GetAppliedEffectsForCharacter(copySourceCharacterId, AppliedEffect.CannotDigivolve));
        gameStateRepository.SetMemory(player, 20);
        IEnumerable<IGameStateAction>? actionsAfterLeavingBattleArea = null;
        setup.ChooseProcedureActionOnce(actions => actionsAfterLeavingBattleArea = actions, digivolveAbilityId);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsAfterLeavingBattleArea);
        Assert.Contains(actionsAfterLeavingBattleArea, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId
            && procedureAction.GameCharacterId == copySourceCharacterId);
        Assert.DoesNotContain(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));
        Assert.Equal(digivolutionCardId, characterRepository.Get(copySourceCharacterId)!.TopCard);
    }

    [Fact]
    public async Task GrantAbilitiesShouldActuallyGrantCannotDigivolveToTargetCharacterAndRefreshWhenTargetMoves()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var gameCharacterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 20);

        var targetCard = new Card
        {
            SetId = "BT1-300",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Red,
            CardName = 300,
            PlayCost = 2,
            Dp = 1000,
        };
        var targetCardId = puzzleHandler.AddCardToLocation(player, targetCard, Location.BattleArea | Location.TopCard);
        var targetCharacterId = puzzleHandler.CreateCharacterOnField(player, targetCardId, Location.BattleArea);

        var grantedAbilityId = abilityService.CreateAbility(targetCardId);
        abilityService.SetAbilityType(grantedAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(grantedAbilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(grantedAbilityId, Location.BattleArea);
        abilityService.SetEffect(grantedAbilityId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(grantedAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetValue(grantedAbilityId, (_, _, _, _, _, _) => 1);
        abilityService.RegisterAbility(grantedAbilityId, targetCardId);

        var grantSourceCard = new Card
        {
            SetId = "BT1-301",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Blue,
            CardName = 301,
            PlayCost = 2,
            Dp = 1000,
        };
        var grantSourceCardId = puzzleHandler.AddCardToLocation(player, grantSourceCard, Location.BattleArea | Location.TopCard);
        var grantSourceCharacterId = puzzleHandler.CreateCharacterOnField(player, grantSourceCardId, Location.BattleArea);

        var digivolutionCard = new Card
        {
            SetId = "BT1-302",
            CardType = CardTypes.Digimon,
            CharacterColour = Colour.Green,
            CardName = 302,
            PlayCost = 1,
            Dp = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);
        var digivolveAbilityId = setup.CreateDigivolveAbility(
            digivolutionCardId,
            target: (_, _, character, _, _) => character == targetCharacterId);

        var grantAbilityId = abilityService.CreateAbility(grantSourceCardId);
        abilityService.SetAbilityType(grantAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(grantAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(grantAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(grantAbilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetEffect(grantAbilityId, AppliedEffect.GrantAbilities);
        abilityService.SetCondition(grantAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(grantAbilityId, (_, _, character, _, _) => character == targetCharacterId);
        abilityService.SetValue(grantAbilityId, (_, _, _, _, _, _) => 1);
        abilityRepository.SetLabelObject(grantAbilityId, grantedAbilityId.ToGuid());
        abilityService.RegisterAbility(grantAbilityId, grantSourceCharacterId);

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        Assert.NotEmpty(appliedEffectService.GetAppliedEffectsForCharacter(targetCharacterId, AppliedEffect.CannotDigivolve));

        IEnumerable<IGameStateAction>? actionsWhileBlocked = null;
        setup.CaptureOpenGameStateActionsOnce(actions => actionsWhileBlocked = actions);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsWhileBlocked);
        Assert.DoesNotContain(actionsWhileBlocked, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId);
        Assert.Contains(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));

        Assert.True(moveZoneService.MoveCharacterBetweenField(
            gameCharacterRepository.Get(targetCharacterId)!,
            Location.BreedingArea));
        gameStateRepository.IncrementPhaseStep();

        Assert.Empty(appliedEffectService.GetAppliedEffectsForCharacter(targetCharacterId, AppliedEffect.CannotDigivolve));
        gameStateRepository.SetMemory(player, 20);
        IEnumerable<IGameStateAction>? actionsAfterLeavingBattleArea = null;
        setup.ChooseProcedureActionOnce(actions => actionsAfterLeavingBattleArea = actions, digivolveAbilityId);
        await puzzleHandler.HandleAsync();
        Assert.NotNull(actionsAfterLeavingBattleArea);
        Assert.Contains(actionsAfterLeavingBattleArea, action => action is ProcedureCardAction procedureAction
            && procedureAction.ProcedureAbilityId == digivolveAbilityId
            && procedureAction.GameCharacterId == targetCharacterId);
        Assert.DoesNotContain(digivolutionCardId, gameFieldRepository.GetCardsInHand(player));
        Assert.Equal(digivolutionCardId, gameCharacterRepository.Get(targetCharacterId)!.TopCard);
    }

    /// <summary>
    /// A mutable box for use inside ability condition delegates. Conditions are functions,
    /// so rather than capturing and reassigning a local bool (which trips "access to modified
    /// closure" warnings, and is genuinely a bit fragile if any code runs between the capture
    /// and the reassignment), we capture a reference to this instead. The reference itself is
    /// never reassigned - only its field mutates - so the closure is unambiguous.
    /// </summary>
    private sealed class ConditionToggle
    {
        public bool IsActive = true;
    }
}
