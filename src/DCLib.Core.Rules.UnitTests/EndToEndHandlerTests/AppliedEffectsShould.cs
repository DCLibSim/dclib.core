namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.Services;
using NSubstitute;
using Services.Ability;
using StateServices;
using Xunit;

public class AppliedEffectsShould
{
    [Fact]
    public async Task AllowDigivolveActionAfterCannotDigivolveEffectStopsApplying()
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

        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Digivolve);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, character, _, _) => character == baseCharacterId);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // CannotDigivolve condition is gated on a toggle we flip mid-test, to
        // simulate the granting ability becoming inactive (e.g. its own
        // condition stops being satisfied) without needing to move any cards.
        var cannotDigivolveState = new ConditionToggle();
        var cannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(cannotDigivolveId, (_, _, _, _, _, _, _, _) => cannotDigivolveState.IsActive);
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(cannotDigivolveId, baseCharacterId);

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.First();
            });

        // Advance to Main phase so digivolution action would be available
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Sanity check - digivolution is blocked while CannotDigivolve applies.
        var actionsWhileBlocked = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(actionsWhileBlocked, a => a is DigivolveCardAction);

        // Act - the ability granting CannotDigivolve stops being satisfied.
        cannotDigivolveState.IsActive = false;

        // NOTE: I need a confirmed way to force a game-state-change re-check here.
        // I'm assuming any state-mutating repository call (as used elsewhere in this
        // file, e.g. IncrementPhaseStep) is sufficient to bump the version the
        // applied-effect service watches. If IncrementPhaseStep isn't safe to call
        // twice in a row, swap this for whatever "poke" your harness normally uses
        // between actions.
        gameStateRepository.IncrementPhaseStep();

        // Assert - the digivolve action is available again now that the continuous
        // ability is no longer active. Before the applied-effects fix, the stale
        // CannotDigivolve entry would have lingered on baseCharacterId and this
        // assertion would still fail.
        var actionsAfterUnblocked = await playerActionService.GetOpenGameActions(player);
        Assert.Contains(actionsAfterUnblocked, a => a is DigivolveCardAction);
    }

    [Fact]
    public async Task NotBlockDigivolveOnCharacterThatDoesNotHaveCannotDigivolveEffect()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var playerActionService = setup.GetRequiredService<PlayerActionService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 20);

        // Character A - will have CannotDigivolve applied to it.
        var cardA = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            DP = 1000,
        };
        var cardIdA = puzzleHandler.AddCardToLocation(player, cardA, Location.BattleArea | Location.TopCard);
        var characterIdA = puzzleHandler.CreateCharacterOnField(player, cardIdA, Location.BattleArea);

        // Character B - unaffected control character.
        var cardB = new Card
        {
            SetId = "BT1-004",
            CardType = CardTypes.Digimon,
            Colour = Colour.Blue,
            CardName = 4,
            PlayCost = 2,
            DP = 1000,
        };
        var cardIdB = puzzleHandler.AddCardToLocation(player, cardB, Location.BattleArea | Location.TopCard);
        var characterIdB = puzzleHandler.CreateCharacterOnField(player, cardIdB, Location.BattleArea);

        var digivolutionCardA = new Card
        {
            SetId = "BT1-002",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 2,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardIdA = puzzleHandler.AddCardToLocation(player, digivolutionCardA, Location.Hand);
        var digivolveAbilityIdA = abilityService.CreateAbility(digivolutionCardIdA);
        abilityService.SetAbilityType(digivolveAbilityIdA, AbilityType.Digivolve);
        abilityService.SetEffect(digivolveAbilityIdA, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityIdA, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityIdA, (_, _, character, _, _) => character == characterIdA);
        abilityService.SetValue(digivolveAbilityIdA, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityIdA, digivolutionCardIdA);

        var digivolutionCardB = new Card
        {
            SetId = "BT1-005",
            CardType = CardTypes.Digimon,
            Colour = Colour.Blue,
            CardName = 5,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardIdB = puzzleHandler.AddCardToLocation(player, digivolutionCardB, Location.Hand);
        var digivolveAbilityIdB = abilityService.CreateAbility(digivolutionCardIdB);
        abilityService.SetAbilityType(digivolveAbilityIdB, AbilityType.Digivolve);
        abilityService.SetEffect(digivolveAbilityIdB, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityIdB, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityIdB, (_, _, character, _, _) => character == characterIdB);
        abilityService.SetValue(digivolveAbilityIdB, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityIdB, digivolutionCardIdB);

        // Only character A gets CannotDigivolve.
        var cannotDigivolveId = abilityService.CreateAbility(cardIdA);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(cannotDigivolveId, characterIdA);

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.First();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Assert - A is blocked, B is not affected by A's applied effect.
        var availableActions = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(availableActions, a => a is DigivolveCardAction da && da.GameCardId == digivolutionCardIdA);
        Assert.Contains(availableActions, a => a is DigivolveCardAction da && da.GameCardId == digivolutionCardIdB);
    }

    [Fact]
    public async Task KeepBlockingDigivolveWhileAnyOfMultipleCannotDigivolveSourcesRemainActive()
    {
        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var playerActionService = setup.GetRequiredService<PlayerActionService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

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
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Digivolve);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, character, _, _) => character == baseCharacterId);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Two independent sources of CannotDigivolve on the same character.
        var firstSource = new ConditionToggle();
        var firstCannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(firstCannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(firstCannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(firstCannotDigivolveId, (_, _, _, _, _, _, _, _) => firstSource.IsActive);
        abilityService.SetValue(firstCannotDigivolveId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(firstCannotDigivolveId, baseCharacterId);

        var secondSource = new ConditionToggle();
        var secondCannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(secondCannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(secondCannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(secondCannotDigivolveId, (_, _, _, _, _, _, _, _) => secondSource.IsActive);
        abilityService.SetValue(secondCannotDigivolveId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(secondCannotDigivolveId, baseCharacterId);

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.First();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        // Sanity check - blocked with both sources active.
        Assert.DoesNotContain(await playerActionService.GetOpenGameActions(player), a => a is DigivolveCardAction);

        // Act - deactivate only the first source.
        firstSource.IsActive = false;
        gameStateRepository.IncrementPhaseStep(); // NOTE: see poke caveat above.

        // Assert - still blocked, because the second source is still active.
        Assert.DoesNotContain(await playerActionService.GetOpenGameActions(player), a => a is DigivolveCardAction);

        // Act - deactivate the second source too.
        secondSource.IsActive = false;
        gameStateRepository.IncrementPhaseStep();

        // Assert - now unblocked, since no active source remains.
        Assert.Contains(await playerActionService.GetOpenGameActions(player), a => a is DigivolveCardAction);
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
        // NOTE: assumes IAppliedEffectService is resolvable from the test DI
        // container (it's `internal`, so this relies on InternalsVisibleTo being
        // set for the test assembly, as appears to already be the case given
        // PlayerActionService is resolved the same way elsewhere in this file).

        // Arrange
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 10);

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
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Digivolve);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, character, _, _) => character == baseCharacterId);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        // Block is unconditionally active.
        var blockAbilityId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(blockAbilityId, AbilityType.Continuous);
        abilityService.SetEffect(blockAbilityId, AppliedEffect.Block);
        abilityService.SetCondition(blockAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(blockAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(blockAbilityId, baseCharacterId);

        // CannotDigivolve is only active once Block has actually been applied -
        // a real dependency on the applied-effect service's own bookkeeping,
        // not just on some other condition being individually satisfied.
        var cannotDigivolveId = abilityService.CreateAbility(baseCardId);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(
            cannotDigivolveId,
            (_, _, _, _, _, _, _, _) => appliedEffectService
                .GetActiveContinuousAbilities()
                .Any(a => a.AbilityIdentifier == blockAbilityId));
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _) => 1);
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

        // And the player-visible consequence matches: digivolution is blocked
        // without needing a separate action or phase step first.
        var availableActions = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(availableActions, a => a is DigivolveCardAction);
    }

    [Fact]
    public async Task AppliedEffectShouldRefreshWhenTargetCharacterLeavesTheBattleArea()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var gameCharacterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var playerActionService = setup.GetRequiredService<PlayerActionService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 15);

        var targetCard = new Card
        {
            SetId = "BT1-100",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 100,
            PlayCost = 2,
            DP = 1000,
        };
        var targetCardId = puzzleHandler.AddCardToLocation(player, targetCard, Location.BattleArea | Location.TopCard);
        var targetCharacterId = puzzleHandler.CreateCharacterOnField(player, targetCardId, Location.BattleArea);

        var digivolutionCard = new Card
        {
            SetId = "BT1-150",
            CardType = CardTypes.Digimon,
            Colour = Colour.Blue,
            CardName = 150,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Digivolve);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, character, _, _) => character == targetCharacterId);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        var cannotDigivolveId = abilityService.CreateAbility(targetCardId);
        abilityService.SetAbilityType(cannotDigivolveId, AbilityType.Continuous);
        abilityService.SetLocation(cannotDigivolveId, Location.BattleArea);
        abilityService.SetTargetLocation(cannotDigivolveId, Location.BattleArea, Location.Unknown);
        abilityService.SetAbilityTypeModifier(cannotDigivolveId, AbilityTypeModifier.Field);
        abilityService.SetEffect(cannotDigivolveId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(cannotDigivolveId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(cannotDigivolveId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(cannotDigivolveId, targetCharacterId);

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.First();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        var actionsWhileBlocked = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(actionsWhileBlocked, a => a is DigivolveCardAction da && da.GameCardId == digivolutionCardId);

        Assert.True(moveZoneService.MoveCharacterBetweenField(
            gameCharacterRepository.Get(targetCharacterId)!,
            Location.BreedingArea));

        var actionsAfterTargetMoves = await playerActionService.GetOpenGameActions(player);
        Assert.Contains(actionsAfterTargetMoves, a => a is DigivolveCardAction da && da.GameCardId == digivolutionCardId);
    }

    [Fact]
    public async Task CopyAbilitiesShouldActuallyGrantCannotDigivolveToCopiedCharacterAndRefreshWhenTargetMoves()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<ICardQueryService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 20);

        var copiedSourceCard = new Card
        {
            SetId = "BT1-200",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 200,
            PlayCost = 2,
            DP = 1000,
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
            Colour = Colour.Blue,
            CardName = 201,
            PlayCost = 2,
            DP = 1000,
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
        abilityService.SetCondition(copiedAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(copiedAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(copiedAbilityId, copiedSourceCardId);

        var registeredCopiedAbility = abilityRepository.GetRegisteredAbilityById(copiedAbilityId)!;
        Assert.Equal(copiedSourceCardId, registeredCopiedAbility.Handler.Value);
        Assert.True(registeredCopiedAbility.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Character));

        var digivolutionCard = new Card
        {
            SetId = "BT1-202",
            CardType = CardTypes.Digimon,
            Colour = Colour.Green,
            CardName = 202,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Digivolve);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, character, _, _) => character == copySourceCharacterId);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        var copyAbilitiesId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilitiesId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilitiesId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetTargetLocation(copyAbilitiesId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetLocation(copyAbilitiesId, Location.BattleArea);
        abilityService.SetEffect(copyAbilitiesId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetCondition(copyAbilitiesId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilitiesId, (_, card, _, _, _) => card == copiedSourceCardId);
        abilityService.SetValue(copyAbilitiesId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(copyAbilitiesId, copySourceCardId);

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.First();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        var copiedAbilities = abilityService
            .GetAbilitiesRegisteredToHandler(copySourceCharacterId)
            .Where(ability => ability.Effect == AppliedEffect.CannotDigivolve && ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Inherited));
        var copiedAbility = Assert.Single(copiedAbilities);
        Assert.True(copiedAbility.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Inherited));
        Assert.Equal(copiedSourceCardId, copiedAbility.Handler.Value);

        var actionsWhileBlocked = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(actionsWhileBlocked, a => a is DigivolveCardAction da && da.GameCardId == digivolutionCardId);

        Assert.True(moveZoneService.MoveCharacterBetweenField(
            characterRepository.Get(copySourceCharacterId)!,
            Location.BreedingArea));
        gameStateRepository.IncrementPhaseStep();

        var actionsAfterMove = await playerActionService.GetOpenGameActions(player);
        Assert.Contains(actionsAfterMove, a => a is DigivolveCardAction da && da.GameCardId == digivolutionCardId);
    }

    [Fact]
    public async Task GrantAbilitiesShouldActuallyGrantCannotDigivolveToTargetCharacterAndRefreshWhenTargetMoves()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var gameCharacterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var playerActionService = setup.GetRequiredService<PlayerActionService>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        gameStateRepository.SetMemory(player, 20);

        var targetCard = new Card
        {
            SetId = "BT1-300",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 300,
            PlayCost = 2,
            DP = 1000,
        };
        var targetCardId = puzzleHandler.AddCardToLocation(player, targetCard, Location.BattleArea | Location.TopCard);
        var targetCharacterId = puzzleHandler.CreateCharacterOnField(player, targetCardId, Location.BattleArea);

        var grantedAbilityId = abilityService.CreateAbility(targetCardId);
        abilityService.SetAbilityType(grantedAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(grantedAbilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(grantedAbilityId, Location.BattleArea);
        abilityService.SetEffect(grantedAbilityId, AppliedEffect.CannotDigivolve);
        abilityService.SetCondition(grantedAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(grantedAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(grantedAbilityId, targetCardId);

        var grantSourceCard = new Card
        {
            SetId = "BT1-301",
            CardType = CardTypes.Digimon,
            Colour = Colour.Blue,
            CardName = 301,
            PlayCost = 2,
            DP = 1000,
        };
        var grantSourceCardId = puzzleHandler.AddCardToLocation(player, grantSourceCard, Location.BattleArea | Location.TopCard);
        var grantSourceCharacterId = puzzleHandler.CreateCharacterOnField(player, grantSourceCardId, Location.BattleArea);

        var digivolutionCard = new Card
        {
            SetId = "BT1-302",
            CardType = CardTypes.Digimon,
            Colour = Colour.Green,
            CardName = 302,
            PlayCost = 1,
            DP = 1000,
        };
        var digivolutionCardId = puzzleHandler.AddCardToLocation(player, digivolutionCard, Location.Hand);
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Digivolve);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, character, _, _) => character == targetCharacterId);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

        var grantAbilityId = abilityService.CreateAbility(grantSourceCardId);
        abilityService.SetAbilityType(grantAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(grantAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(grantAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(grantAbilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetEffect(grantAbilityId, AppliedEffect.GrantAbilities);
        abilityService.SetCondition(grantAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(grantAbilityId, (_, _, character, _, _) => character == targetCharacterId);
        abilityService.SetValue(grantAbilityId, (_, _, _, _, _) => 1);
        abilityRepository.SetLabelObject(grantAbilityId, grantedAbilityId.ToGuid());
        abilityService.RegisterAbility(grantAbilityId, grantSourceCharacterId);

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.First();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        var actionsWhileBlocked = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(actionsWhileBlocked, a => a is DigivolveCardAction da && da.GameCardId == digivolutionCardId);

        Assert.True(moveZoneService.MoveCharacterBetweenField(
            gameCharacterRepository.Get(targetCharacterId)!,
            Location.BreedingArea));
        gameStateRepository.IncrementPhaseStep();

        var actionsAfterTargetMoves = await playerActionService.GetOpenGameActions(player);
        Assert.Contains(actionsAfterTargetMoves, a => a is DigivolveCardAction da && da.GameCardId == digivolutionCardId);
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