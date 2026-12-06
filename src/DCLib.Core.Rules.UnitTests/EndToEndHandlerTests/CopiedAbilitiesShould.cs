namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.AppliedEffect;
using AbilityStateServices.ManualAbility;
using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Services.AbilityService;
using AtomicActions.Move;
using BaseQueryServices.Abilities;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedQueryServices.Cards;
using GameplayServices.PlayerAction;
using Mocking;
using NSubstitute;
using Xunit;

public class CopiedAbilitiesShould
{
    [Fact]
    public async Task PreserveOncePerTurnCountWhenCopyAbilityDeactivatesAndReactivates()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        setup.GetRequiredService<PlayerActionService>();
        var player = new Player(0);
        var copyEffectActive = new ConditionToggle();
        var operationRuns = 0;

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);

        // 1. Set up the source ability and the conditional duplicate ability on the same character stack.
        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-OPT-SOURCE",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 10,
                PlayCost = 2,
                Dp = 1000,
            },
            Location.BattleArea | Location.TopCard);
        var copySourceCharacterId = puzzleHandler.CreateCharacterOnField(player, copiedFromCardId, Location.BattleArea);

        var copySourceCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-OPT",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Blue,
                CardName = 11,
                PlayCost = 2,
                Dp = 1000,
            },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(copySourceCharacterId)!,
            cardQueryService.GetCardById(copySourceCardId)));
        Assert.Equal(copySourceCardId, characterRepository.Get(copySourceCharacterId)!.TopCard);
        Assert.Equal(copiedFromCardId, Assert.Single(characterRepository.Get(copySourceCharacterId)!.DigivolutionCards));

        var copiedAbilityId = abilityService.CreateAbility(copiedFromCardId);
        abilityService.SetAbilityType(copiedAbilityId, AbilityType.Manual);
        abilityService.SetAbilityTypeModifier(copiedAbilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(copiedAbilityId, Location.BattleArea);
        abilityService.SetCondition(copiedAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetActivation(copiedAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(copiedAbilityId, (_, _, _, _, _, _, _) =>
        {
            operationRuns++;
            return Task.FromResult(0);
        });
        abilityRepository.SetActivationLimit(
            copiedAbilityId,
            new ActivationCountLimit(1, 1, AbilityCountResetType.Turn, null));
        abilityService.RegisterAbility(copiedAbilityId, copiedFromCardId);

        var copyAbilityId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbilityId, (_, _, _, _, _, _) => (int) AbilityTypeModifier.Inherited);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _) => copyEffectActive.IsActive);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copySourceCardId);

        // We need the copied ability id, so we should refresh the list before-hand.
        appliedEffectService.GetActiveContinuousAbilities();
        var copiedGrantedAbilityId = queryAbilityService
            .GetAbilitiesRegisteredToHandler(copySourceCharacterId)
            .Single(ability => ability.OriginalSource == copiedFromCardId
                               && ability.AbilityIdentifier != copiedAbilityId)
            .AbilityIdentifier;

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.OfType<ManualAbilityAction>()
                           .FirstOrDefault(action => action.AbilityId == copiedGrantedAbilityId)
                       ?? actions.First();
            });

        // 2. Activate the duplicate once through PuzzleHandler.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        await puzzleHandler.HandleAsync();
        Assert.Equal(1, operationRuns);

        // 3. Stop and restore the duplicate effect, then verify the copied ability remains spent.
        copyEffectActive.IsActive = false;
        gameStateRepository.IncrementPhaseStep();
        appliedEffectService.GetActiveContinuousAbilities();

        copyEffectActive.IsActive = true;
        gameStateRepository.IncrementPhaseStep();
        appliedEffectService.GetActiveContinuousAbilities();

        var reactivatedAbility = abilityRepository.GetRegisteredAbilityById(copiedGrantedAbilityId);
        Assert.NotNull(reactivatedAbility);
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Equal(1, operationRuns);
    }

    [Fact]
    public async Task PreserveOncePerTurnCountWhenTopCardCopyAbilityReturnsAfterDeDigivolution()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var manualAbilityService = setup.GetRequiredService<IManualAbilityService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);

        // 1. Set up the copier on the top card and a once-per-turn ability on the last digivolution card.
        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-TOP-SOURCE",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 21,
                PlayCost = 2,
                Dp = 2000,
            },
            Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, copiedFromCardId, Location.BattleArea);
        var copierCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-TOP-COPIER",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Blue,
                CardName = 20,
                PlayCost = 2,
                Dp = 2000,
            },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(copierCardId)));
        Assert.Equal(copierCardId, characterRepository.Get(characterId)!.TopCard);
        Assert.Equal(copiedFromCardId, Assert.Single(characterRepository.Get(characterId)!.DigivolutionCards));
        var operationRuns = 0;
        var copiedAbilityId = CreateOncePerTurnAbility(abilityService, abilityRepository, copiedFromCardId, () => operationRuns++);

        var copyAbilityId = abilityService.CreateAbility(copierCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea | Location.TopCard);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbilityId, (_, _, _, _, _, _) => (int) AbilityTypeModifier.Inherited);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copierCardId);

        appliedEffectService.GetActiveContinuousAbilities();
        Assert.True(appliedEffectService.IsActive(abilityRepository.GetRegisteredAbilityById(copyAbilityId)!));
        var copiedGrantId = queryAbilityService.GetAbilitiesRegisteredToHandler(characterId)
            .Single(a => a.OriginalSource == copiedFromCardId && a.AbilityIdentifier != copiedAbilityId)
            .AbilityIdentifier;
        var selectedGrantId = copiedGrantId;
        IEnumerable<IGameStateAction> offeredActions = [];
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                offeredActions = actions.ToArray();
                return actions.OfType<ManualAbilityAction>()
                           .FirstOrDefault(action => action.AbilityId == selectedGrantId) as IGameStateAction
                       ?? new PassTurnAction();
            });

        // 2. Activate the copied ability once so its once-per-turn limit is spent.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ManualAbilityAction activateAction
                                                  && activateAction.AbilityId == copiedGrantId);
        Assert.Equal(1, operationRuns);

        var copiedFromFieldId = cardQueryService.GetCardById(copiedFromCardId).FieldId;

        // 3. Digivolve a new card over the copier, leaving the copied-from card in its original stack position.
        var replacementTopCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-TOP-REPLACEMENT",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Green,
                CardName = 22,
                PlayCost = 2,
                Dp = 2000,
            },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(replacementTopCardId)));
        appliedEffectService.GetActiveContinuousAbilities();
        Assert.Equal(replacementTopCardId, characterRepository.Get(characterId)!.TopCard);
        Assert.Equal(copiedFromCardId, characterRepository.Get(characterId)!.DigivolutionCards[^1]);
        Assert.Equal(copiedFromFieldId, cardQueryService.GetCardById(copiedFromCardId).FieldId);
        Assert.False(appliedEffectService.IsActive(abilityRepository.GetRegisteredAbilityById(copyAbilityId)!));
        Assert.Null(abilityRepository.GetRegisteredAbilityById(copiedGrantId));

        // 4. De-digivolve by trashing only the replacement top card; the copier and source card stay in the stack.
        Assert.Equal(replacementTopCardId, characterRepository.RemoveTopCard(characterId));
        Assert.Equal(1, moveZoneService.TrashCards([cardQueryService.GetCardById(replacementTopCardId)!]));
        appliedEffectService.GetActiveContinuousAbilities();
        Assert.Equal(copierCardId, characterRepository.Get(characterId)!.TopCard);
        Assert.Equal(copiedFromCardId, Assert.Single(characterRepository.Get(characterId)!.DigivolutionCards));
        Assert.Equal(copiedFromFieldId, cardQueryService.GetCardById(copiedFromCardId).FieldId);

        Assert.True(appliedEffectService.IsActive(abilityRepository.GetRegisteredAbilityById(copyAbilityId)!));
        var reactivatedGrant = abilityRepository.GetRegisteredAbilityById(copiedGrantId);
        Assert.NotNull(reactivatedGrant);
        Assert.True(manualAbilityService.IsActive(reactivatedGrant));

        // 5. The copied ability is active again, but PuzzleHandler must not offer it because its limit remains spent.
        selectedGrantId = copiedGrantId;
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.DoesNotContain(offeredActions, action => action is ManualAbilityAction activateAction
                                                        && activateAction.AbilityId == copiedGrantId);
        Assert.Equal(1, operationRuns);
    }

    [Fact]
    public async Task PreserveOncePerTurnCountWhenReplacingNthDigivolutionCard()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var manualAbilityService = setup.GetRequiredService<IManualAbilityService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);

        // 1. Initial setup: the bottom (last) digivolution card has a once-per-turn
        // ability, and the character's top card duplicates the last card's abilities.
        var topCardId = puzzleHandler.AddCardToLocation(player,
            new Card
            {
                SetId = "COPY-NTH-TOP",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Blue,
                CardName = 30,
                PlayCost = 2,
                Dp = 1000,
            },
            Location.BattleArea | Location.TopCard);
        var firstCardId = puzzleHandler.AddCardToLocation(player,
            new Card
            {
                SetId = "COPY-NTH-FIRST",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 31,
                PlayCost = 2,
                Dp = 1000,
            },
            Location.Hand);
        var secondCardId = puzzleHandler.AddCardToLocation(player,
            new Card
            {
                SetId = "COPY-NTH-SECOND",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 32,
                PlayCost = 2,
                Dp = 1000,
            },
            Location.Hand);
        var characterId = puzzleHandler.CreateCharacterOnField(player, firstCardId, Location.BattleArea);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(secondCardId)));
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(topCardId)));
        Assert.Equal(topCardId, characterRepository.Get(characterId)!.TopCard);
        Assert.Equal(new[] { secondCardId, firstCardId }, characterRepository.Get(characterId)!.DigivolutionCards);

        var operationRuns = 0;
        var copiedCardAbilityId = CreateOncePerTurnAbility(abilityService, abilityRepository, firstCardId, () => operationRuns++);
        var copiedCardFieldId = cardQueryService.GetCardById(firstCardId).FieldId;
        var replacementCardId = puzzleHandler.AddCardToLocation(player,
            new Card
            {
                SetId = "COPY-NTH-REPLACEMENT",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Green,
                CardName = 33,
                PlayCost = 2,
                Dp = 1000,
            },
            Location.Hand);
        var replacementAbilityId = CreateOncePerTurnAbility(abilityService, abilityRepository, replacementCardId, () => { });
        var copyAbilityId = abilityService.CreateAbility(topCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbilityId, (_, _, _, _, _, _) => (int) AbilityTypeModifier.Inherited);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) =>
        {
            var currentCharacter = characterRepository.Get(characterId);
            return currentCharacter is not null
                   && currentCharacter.DigivolutionCards.Count > 0
                   && card == currentCharacter.DigivolutionCards[^1];
        });
        abilityService.RegisterAbility(copyAbilityId, topCardId);

        appliedEffectService.GetActiveContinuousAbilities();
        var character = characterRepository.Get(characterId)
                        ?? throw new InvalidOperationException($"Character {characterId} was not found.");
        Assert.Equal(firstCardId, character.DigivolutionCards[^1]);
        var originalGrantId = queryAbilityService.GetAbilitiesRegisteredToHandler(characterId)
            .Single(a => a.OriginalSource == firstCardId && a.AbilityIdentifier != copiedCardAbilityId)
            .AbilityIdentifier;
        var selectedGrantId = originalGrantId;
        IEnumerable<IGameStateAction> offeredActions = [];
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                offeredActions = actions.ToArray();
                return actions.OfType<ManualAbilityAction>()
                           .FirstOrDefault(action => action.AbilityId == selectedGrantId) as IGameStateAction
                       ?? new PassTurnAction();
            });

        // 2. Activate the copied ability once before changing which card occupies the last stack position.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ManualAbilityAction activateAction
                                                  && activateAction.AbilityId == originalGrantId);
        Assert.Equal(1, operationRuns);
        Assert.Equal(copiedCardFieldId, cardQueryService.GetCardById(firstCardId).FieldId);

        // 3. Add a replacement at the same (last-card) stack position. The copied-from
        // card stays in the digivolution area; only the new card moves from hand.
        Assert.True(moveZoneService.AddCardToCharacterBottomDigivolutionCard(
            cardQueryService.GetCardById(replacementCardId),
            characterRepository.Get(characterId)!));
        appliedEffectService.GetActiveContinuousAbilities();
        Assert.Equal(replacementCardId, characterRepository.Get(characterId)!.DigivolutionCards[^1]);
        Assert.Equal(copiedCardFieldId, cardQueryService.GetCardById(firstCardId).FieldId);
        Assert.Null(abilityRepository.GetRegisteredAbilityById(originalGrantId));

        var replacementGrantId = queryAbilityService.GetAbilitiesRegisteredToHandler(characterId)
            .Single(a => a.OriginalSource == replacementCardId && a.AbilityIdentifier != replacementAbilityId)
            .AbilityIdentifier;
        Assert.NotEqual(originalGrantId, replacementGrantId);

        // 4. Remove only the replacement to hand. The original copied-from card never
        // leaves the stack, so its copied ability becomes active again with its count spent.
        Assert.Equal(1, await moveZoneService.AddToHand([cardQueryService.GetCardById(replacementCardId)]));
        appliedEffectService.GetActiveContinuousAbilities();

        var reactivatedGrant = queryAbilityService.GetAbilitiesRegisteredToHandler(characterId)
            .Single(a => a.OriginalSource == firstCardId && a.AbilityIdentifier != copiedCardAbilityId);
        Assert.Equal(firstCardId, characterRepository.Get(characterId)!.DigivolutionCards[^1]);
        Assert.Equal(copiedCardFieldId, cardQueryService.GetCardById(firstCardId).FieldId);
        Assert.Equal(originalGrantId, reactivatedGrant.AbilityIdentifier);
        selectedGrantId = reactivatedGrant.AbilityIdentifier;
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.True(manualAbilityService.IsActive(reactivatedGrant));
        Assert.DoesNotContain(offeredActions, action => action is ManualAbilityAction activateAction
                                                        && activateAction.AbilityId == reactivatedGrant.AbilityIdentifier);
        Assert.Equal(1, operationRuns);
    }

    [Fact]
    public async Task ResetOncePerTurnCountWhenTrashedDigivolutionCardReturns()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);

        // 1. Set up the copier on top and a once-per-turn ability on the last digivolution card.
        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-TRASHED-DIGIVOLUTION",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 34,
                PlayCost = 2,
                Dp = 2000,
            },
            Location.BattleArea | Location.TopCard);
        var sourceTopCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-TRASHED-DIGIVOLUTION-TOP",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Blue,
                CardName = 35,
                PlayCost = 2,
                Dp = 2000,
            },
            Location.Hand);
        var characterId = puzzleHandler.CreateCharacterOnField(player, copiedFromCardId, Location.BattleArea);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(sourceTopCardId)));
        Assert.Equal(sourceTopCardId, characterRepository.Get(characterId)!.TopCard);
        Assert.Equal(copiedFromCardId, Assert.Single(characterRepository.Get(characterId)!.DigivolutionCards));

        var operationRuns = 0;
        var copiedAbilityId = CreateOncePerTurnAbility(abilityService, abilityRepository, copiedFromCardId, () => operationRuns++);

        var copyAbilityId = abilityService.CreateAbility(sourceTopCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbilityId, (_, _, _, _, _, _) => (int) AbilityTypeModifier.Inherited);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, sourceTopCardId);

        appliedEffectService.GetActiveContinuousAbilities();
        var copiedGrant = queryAbilityService.GetAbilitiesRegisteredToHandler(characterId)
            .Single(ability => ability.OriginalSource == copiedFromCardId
                               && ability.AbilityIdentifier != copiedAbilityId);
        var currentGrantId = copiedGrant.AbilityIdentifier;
        var copiedFromCard = cardQueryService.GetCardById(copiedFromCardId);
        var originalFieldId = copiedFromCard.FieldId;
        IEnumerable<IGameStateAction> offeredActions = [];
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                offeredActions = actions.ToArray();
                return actions.OfType<ManualAbilityAction>()
                           .FirstOrDefault(action => action.AbilityId == currentGrantId) as IGameStateAction
                       ?? new PassTurnAction();
            });

        // 2. Activate the copied ability once through PuzzleHandler.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ManualAbilityAction activateAction
                                                  && activateAction.AbilityId == copiedGrant.AbilityIdentifier);
        Assert.Equal(1, operationRuns);

        // 3. Trash and return the source card, then restore the copier to the top.
        Assert.Equal(1, moveZoneService.TrashCards([copiedFromCard]));
        Assert.NotEqual(originalFieldId, copiedFromCard.FieldId);
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.Equal(1, await moveZoneService.AddToHand([copiedFromCard]));
        var handFieldId = copiedFromCard.FieldId;
        Assert.NotEqual(originalFieldId, handFieldId);
        Assert.True(moveZoneService.DigivolveCharacter(characterRepository.Get(characterId)!, copiedFromCard));
        Assert.NotEqual(handFieldId, copiedFromCard.FieldId);
        var copySourceCard = cardQueryService.GetCardById(sourceTopCardId);
        Assert.Equal(1, await moveZoneService.AddToHand([copySourceCard]));
        Assert.True(moveZoneService.DigivolveCharacter(characterRepository.Get(characterId)!, copySourceCard));
        Assert.Equal(sourceTopCardId, characterRepository.Get(characterId)!.TopCard);
        Assert.Equal(copiedFromCardId, Assert.Single(characterRepository.Get(characterId)!.DigivolutionCards));
        appliedEffectService.GetActiveContinuousAbilities();

        var returnedGrant = queryAbilityService.GetAbilitiesRegisteredToHandler(characterId)
            .Single(ability => ability.OriginalSource == copiedFromCardId
                               && ability.AbilityIdentifier != copiedAbilityId);
        Assert.NotEqual(copiedGrant.AbilityIdentifier, returnedGrant.AbilityIdentifier);
        currentGrantId = returnedGrant.AbilityIdentifier;

        // 4. Activate the newly registered copy; leaving the game and returning resets its count.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ManualAbilityAction activateAction
                                                  && activateAction.AbilityId == returnedGrant.AbilityIdentifier);
        Assert.Equal(2, operationRuns);
    }

    [Fact]
    public async Task ResetOncePerTurnCountWhenRemovedTopCardReturns()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var manualAbilityService = setup.GetRequiredService<IManualAbilityService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);

        // 1. Set up the copier on top of the character and the source ability on its last digivolution card.
        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-REMOVED-TOP-SOURCE",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 38,
                PlayCost = 2,
                Dp = 2000,
            },
            Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, copiedFromCardId, Location.BattleArea);
        var copierCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-REMOVED-TOP-COPIER",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Blue,
                CardName = 37,
                PlayCost = 2,
                Dp = 2000,
            },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(copierCardId)));
        Assert.Equal(copierCardId, characterRepository.Get(characterId)!.TopCard);
        Assert.Equal(copiedFromCardId, Assert.Single(characterRepository.Get(characterId)!.DigivolutionCards));
        var operationRuns = 0;
        var copiedAbilityId = CreateOncePerTurnAbility(abilityService, abilityRepository, copiedFromCardId, () => operationRuns++);

        var copyAbilityId = abilityService.CreateAbility(copierCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Field | AbilityTypeModifier.Character);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea | Location.TopCard);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbilityId, (_, _, _, _, _, _) => (int) AbilityTypeModifier.Inherited);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copierCardId);

        appliedEffectService.GetActiveContinuousAbilities();
        Assert.True(appliedEffectService.IsActive(abilityRepository.GetRegisteredAbilityById(copyAbilityId)!));
        var copiedGrant = queryAbilityService.GetAbilitiesRegisteredToHandler(characterId)
            .Single(ability => ability.OriginalSource == copiedFromCardId
                               && ability.AbilityIdentifier != copiedAbilityId
                               && ability.AbilityIdentifier != copyAbilityId);
        var currentGrantId = copiedGrant.AbilityIdentifier;
        var originalCopierFieldId = cardQueryService.GetCardById(copierCardId).FieldId;
        var copiedFromFieldId = cardQueryService.GetCardById(copiedFromCardId).FieldId;
        IEnumerable<IGameStateAction> offeredActions = [];
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                offeredActions = actions.ToArray();
                return actions.OfType<ManualAbilityAction>().FirstOrDefault() as IGameStateAction ?? new PassTurnAction();
            });

        // 2. Activate the copied ability once through PuzzleHandler.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        Assert.True(manualAbilityService.IsActive(abilityRepository.GetRegisteredAbilityById(currentGrantId)!));
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ManualAbilityAction activateAction
                                                  && activateAction.AbilityId == copiedGrant.AbilityIdentifier);
        Assert.Equal(1, operationRuns);

        // 3. De-digivolve by detaching the top copier and trashing it through MoveZoneService.
        Assert.Equal(copierCardId, characterRepository.RemoveTopCard(characterId));
        Assert.Equal(1, moveZoneService.TrashCards([cardQueryService.GetCardById(copierCardId)!]));
        var trashedCopierFieldId = cardQueryService.GetCardById(copierCardId).FieldId;
        Assert.NotEqual(originalCopierFieldId, trashedCopierFieldId);
        Assert.Equal(copiedFromCardId, characterRepository.Get(characterId)!.TopCard);
        Assert.Empty(characterRepository.Get(characterId)!.DigivolutionCards);
        appliedEffectService.GetActiveContinuousAbilities();
        Assert.False(appliedEffectService.IsActive(abilityRepository.GetRegisteredAbilityById(copyAbilityId)!));
        Assert.Null(abilityRepository.GetRegisteredAbilityById(currentGrantId));
        Assert.Equal(copiedFromFieldId, cardQueryService.GetCardById(copiedFromCardId).FieldId);

        // 4. Return the same copier to hand and digivolve it back onto the character.
        var returnedCopierFieldId = cardQueryService.GetCardById(copierCardId).FieldId;
        Assert.NotEqual(originalCopierFieldId, returnedCopierFieldId);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(copierCardId)));
        Assert.NotEqual(returnedCopierFieldId, cardQueryService.GetCardById(copierCardId).FieldId);
        Assert.Equal(copierCardId, characterRepository.Get(characterId)!.TopCard);
        Assert.Equal(copiedFromCardId, Assert.Single(characterRepository.Get(characterId)!.DigivolutionCards));
        appliedEffectService.GetActiveContinuousAbilities();

        // 5. The copier and its copied ability are active again, with a reset activation count.
        Assert.True(appliedEffectService.IsActive(abilityRepository.GetRegisteredAbilityById(copyAbilityId)!));
        Assert.Equal(copiedFromFieldId, cardQueryService.GetCardById(copiedFromCardId).FieldId);
        var returnedGrant = queryAbilityService.GetAbilitiesRegisteredToHandler(characterId)
            .Single(ability => ability.OriginalSource == copiedFromCardId
                               && ability.AbilityIdentifier != copiedAbilityId
                               && ability.AbilityIdentifier != copyAbilityId);
        Assert.NotEqual(copiedGrant.AbilityIdentifier, returnedGrant.AbilityIdentifier);
        Assert.True(manualAbilityService.IsActive(returnedGrant));
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ManualAbilityAction activateAction
                                                  && activateAction.AbilityId == returnedGrant.AbilityIdentifier);
        Assert.Equal(2, operationRuns);
    }

    [Fact]
    public async Task DoesNotTriggerCopiedAbilityWhenItsConditionIsFalse()
    {
        // 1. Set up the source trigger and duplicate ability with a condition that rejects activation.
        var (setup, _, destinationCharacterId, copiedAbilityId, _) = CreateCopiedTriggeredAbilityScenario(
            condition: (_, _, _, _, _, _, _) => false,
            triggerEvent: TriggerEvent.Digivolved);
        var triggerService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        // 2. Check the matching event and verify the copied trigger is excluded.
        var triggered = await triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.Digivolved], TargetCharacters = [destinationCharacterId], EventReason = Reason.None
        });

        Assert.DoesNotContain(triggered, ability => ability.AbilityIdentifier == copiedAbilityId);
    }

    [Fact]
    public async Task DoesNotTriggerCopiedAbilityForAnotherEvent()
    {
        // 1. Set up an eligible copied trigger that listens for a digivolution event.
        var (setup, _, destinationCharacterId, copiedAbilityId, _) = CreateCopiedTriggeredAbilityScenario(
            condition: (_, _, _, _, _, _, _) => true,
            triggerEvent: TriggerEvent.Digivolved);
        var triggerService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        // 2. Send a different event and verify the copied trigger is excluded.
        var triggered = await triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.Played], TargetCharacters = [destinationCharacterId], EventReason = Reason.None
        });

        Assert.DoesNotContain(triggered, ability => ability.AbilityIdentifier == copiedAbilityId);
    }

    [Fact]
    public async Task DoesNotActivateCopiedTriggerWhenCopySourceLeavesBeforeResolution()
    {
        // 1. Set up a copied trigger and queue its triggering event on the ability stack.
        var (setup, copySourceCharacterId, destinationCharacterId, _, operationRuns) =
            CreateCopiedTriggeredAbilityScenario(
                condition: (_, _, _, _, _, _, _) => true,
                triggerEvent: TriggerEvent.Digivolved);
        var triggerService = setup.GetRequiredService<ITriggeredAbilityStackService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var gameMessageService = setup.MockGameMessageService;

        gameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var abilities = callInfo.ArgAt<IEnumerable<AbilityId>>(1);
                return Task.FromResult<AbilityId?>(abilities.FirstOrDefault());
            });

        await triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.Digivolved], TargetCharacters = [destinationCharacterId], EventReason = Reason.None
        });
        triggerService.AddTriggerClusterToAbilityStack();

        // 2. Move the copier's character to the breeding area before resolving the queued trigger.
        Assert.True(moveZoneService.MoveCharacterBetweenField(
            characterRepository.Get(copySourceCharacterId)!,
            Location.BreedingArea));

        // 3. Resolve through PuzzleHandler and verify the copied trigger no longer activates.
        await setup.PuzzleHandler.HandleAsync();

        Assert.Equal(0, operationRuns.Value);
    }

    [Fact]
    public async Task DoesNotActivateCopiedTriggerWhenCopyEffectStopsApplyingBeforeResolution()
    {
        // 1. Set up a copied trigger and queue its triggering event on the ability stack.
        var copyEffectActive = new ConditionToggle();
        var (setup, _, destinationCharacterId, _, operationRuns) =
            CreateCopiedTriggeredAbilityScenario(
                condition: (_, _, _, _, _, _, _) => true,
                triggerEvent: TriggerEvent.Digivolved,
                copyEffectCondition: (_, _, _, _, _, _, _) => copyEffectActive.IsActive);
        var triggerService = setup.GetRequiredService<ITriggeredAbilityStackService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        setup.GetRequiredService<IAppliedEffectService>();
        var gameMessageService = setup.MockGameMessageService;

        gameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var abilities = callInfo.ArgAt<IEnumerable<AbilityId>>(1);
                return Task.FromResult<AbilityId?>(abilities.FirstOrDefault());
            });

        await triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.Digivolved], TargetCharacters = [destinationCharacterId], EventReason = Reason.None
        });
        triggerService.AddTriggerClusterToAbilityStack();

        // 2. Stop the copy effect before PuzzleHandler resolves the queued trigger.
        copyEffectActive.IsActive = false;
        gameStateRepository.IncrementPhaseStep();

        await setup.PuzzleHandler.HandleAsync();

        // 3. Verify the copied trigger did not activate after its copy effect stopped applying.
        Assert.Equal(0, operationRuns.Value);
    }

    [Fact]
    public async Task DoesNotActivateCopiedTopCardTriggerAfterSourceDeDigivolvesBeforeResolution()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var triggerService = setup.GetRequiredService<ITriggeredAbilityStackService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();

        // Developer requirement: a copied trigger from a character's top card is queued. A second trigger then
        // de-digivolves that source, leaving the original ability on its card but invalidating the copied ability.
        var sourceBaseCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-TOP-BASE",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 1,
                PlayCost = 2,
                Dp = 1000,
            },
            Location.BattleArea | Location.TopCard);
        var sourceCharacterId = puzzleHandler.CreateCharacterOnField(
            player,
            sourceBaseCardId,
            Location.BattleArea);
        var sourceTopCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-TOP-SOURCE",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 2,
                PlayCost = 3,
                Dp = 2000,
            },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(sourceCharacterId)!,
            cardQueryService.GetCardById(sourceTopCardId)));

        var copiedTriggerRuns = 0;
        var originalTriggerId = abilityService.CreateAbility(sourceTopCardId);
        abilityService.SetAbilityType(originalTriggerId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(originalTriggerId, AbilityTypeModifier.Character);
        abilityService.SetLocation(originalTriggerId, Location.BattleArea);
        abilityService.SetEvent(originalTriggerId, TriggerEvent.Digivolved);
        abilityService.SetCondition(originalTriggerId, (triggeredAbilityId, _, _, _, _, _, _) =>
            triggeredAbilityId != originalTriggerId);
        abilityService.SetOperation(originalTriggerId, (_, _, _, _, _, _, _) =>
        {
            copiedTriggerRuns++;
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(originalTriggerId, sourceTopCardId);

        var deDigivolveRuns = 0;
        var deDigivolveAbilityId = abilityService.CreateAbility(sourceBaseCardId);
        abilityService.SetAbilityType(deDigivolveAbilityId, AbilityType.Triggered);
        abilityService.SetLocation(deDigivolveAbilityId, Location.BattleArea);
        abilityService.SetEvent(deDigivolveAbilityId, TriggerEvent.Digivolved);
        abilityService.SetCondition(deDigivolveAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(deDigivolveAbilityId, async (_, _, _, _, _, _, _) =>
        {
            deDigivolveRuns++;
            await moveZoneService.AddToHand(
                [cardQueryService.GetCardById(sourceTopCardId)],
                Reason.Effect);
            return 0;
        });
        abilityService.RegisterAbility(deDigivolveAbilityId, sourceCharacterId);

        var copyAbilityId = abilityService.CreateAbility(sourceBaseCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbilityId, (_, _, _, _, _, _) => (int) AbilityTypeModifier.Character);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == sourceTopCardId);
        abilityService.RegisterAbility(copyAbilityId, sourceCharacterId);

        appliedEffectService.GetActiveContinuousAbilities();
        var copiedTriggerIds = queryAbilityService.GetAbilitiesRegisteredToHandler(sourceCharacterId)
            .Where(ability => ability.OriginalSource == sourceTopCardId
                              && ability.AbilityIdentifier != originalTriggerId)
            .Select(ability => ability.AbilityIdentifier)
            .ToHashSet();

        var gameMessageService = setup.MockGameMessageService;
        gameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var abilities = callInfo.ArgAt<IEnumerable<AbilityId>>(1);
                return Task.FromResult<AbilityId?>(abilities.Contains(deDigivolveAbilityId)
                    ? deDigivolveAbilityId
                    : abilities.FirstOrDefault());
            });

        // Queue both triggers on the source character. Resolve de-digivolution first through PuzzleHandler.
        var triggeredAbilities = await triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.Digivolved],
            TargetCharacters = [sourceCharacterId],
            EventReason = Reason.None,
        });
        Assert.Contains(triggeredAbilities, ability => copiedTriggerIds.Contains(ability.AbilityIdentifier));
        Assert.Contains(triggeredAbilities, ability => ability.AbilityIdentifier == deDigivolveAbilityId);
        triggerService.AddTriggerClusterToAbilityStack();

        await puzzleHandler.HandleAsync();

        Assert.Equal(1, deDigivolveRuns);
        Assert.Equal(sourceBaseCardId, characterRepository.Get(sourceCharacterId)!.TopCard);
        Assert.NotNull(abilityRepository.GetRegisteredAbilityById(originalTriggerId));
        Assert.All(copiedTriggerIds, id => Assert.Null(abilityRepository.GetRegisteredAbilityById(id)));
        Assert.Equal(0, copiedTriggerRuns);
    }

    [Fact]
    public async Task CopyTriggeredAbilityFromDigivolutionCardAndTriggerItOnDestinationCharacter()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var triggerService = setup.GetRequiredService<ITriggeredAbilityStackService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var queryAbilityService = setup.GetRequiredService<IQueryAbilityService>();
        
        var player = new Player(0);
        puzzleHandler.InitializeDuelPuzzle();
        puzzleHandler.InitializeDuelPuzzle();

        // 1. Set up the trigger on a digivolution card and the duplicate effect on the top card.
        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "BT1-COPY-SOURCE",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 1,
                PlayCost = 2,
                Dp = 1000,
            },
            Location.BattleArea | Location.TopCard);
        var copySourceCharacterId = puzzleHandler.CreateCharacterOnField(
            player,
            copiedFromCardId,
            Location.BattleArea);

        var copySourceCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "BT1-COPY-EFFECT",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Blue,
                CardName = 2,
                PlayCost = 2,
                Dp = 1000,
            },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(copySourceCharacterId)!,
            cardQueryService.GetCardById(copySourceCardId)));
        Assert.Equal(copySourceCardId, characterRepository.Get(copySourceCharacterId)!.TopCard);
        Assert.Equal(copiedFromCardId, Assert.Single(characterRepository.Get(copySourceCharacterId)!.DigivolutionCards));

        var operationRuns = 0;
        var copiedTriggerId = abilityService.CreateAbility(copiedFromCardId);
        abilityService.SetAbilityType(copiedTriggerId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(copiedTriggerId, AbilityTypeModifier.Character);
        abilityService.SetLocation(copiedTriggerId, Location.BattleArea);
        abilityService.SetEvent(copiedTriggerId, TriggerEvent.Digivolved);
        abilityService.SetCondition(copiedTriggerId, (triggeredAbilityId, _, _, _, _, _, _) =>
            triggeredAbilityId != copiedTriggerId);
        abilityService.SetOperation(copiedTriggerId, (_, _, _, _, _, _, _) =>
        {
            operationRuns++;
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(copiedTriggerId, copiedFromCardId);

        var copyAbilityId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbilityId, (_, _, _, _, _, _) => (int) AbilityTypeModifier.Inherited);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copySourceCardId);

        appliedEffectService.GetActiveContinuousAbilities();
        var copiedTrigger = queryAbilityService.GetAbilitiesRegisteredToHandler(copySourceCharacterId)
            .Single(ability => ability.OriginalSource == copiedFromCardId
                               && ability.AbilityIdentifier != copiedTriggerId);
        Assert.True(copiedTrigger.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Inherited));

        gameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var abilities = callInfo.ArgAt<IEnumerable<AbilityId>>(1);
                return Task.FromResult<AbilityId?>(abilities.Single(id => id == copiedTrigger.AbilityIdentifier));
            });

        // 2. Create the digivolution trigger cluster and resolve the copied trigger through PuzzleHandler.
        var triggeredAbilities = await triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvents = [TriggerEvent.Digivolved], TargetCharacters = [copySourceCharacterId], EventReason = Reason.None
        });
        Assert.Contains(triggeredAbilities, ability => ability.AbilityIdentifier == copiedTrigger.AbilityIdentifier);
        triggerService.AddTriggerClusterToAbilityStack();
        await puzzleHandler.HandleAsync();

        Assert.Equal(1, operationRuns);
    }

    private static (PuzzleHandlerMockCreation Setup, GameCharacterId CopySourceCharacterId, GameCharacterId DestinationCharacterId, AbilityId CopiedAbilityId, Counter
        OperationRuns)
        CreateCopiedTriggeredAbilityScenario(
            ConditionFunc condition,
            TriggerEvent triggerEvent,
            ConditionFunc? copyEffectCondition = null)
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<IQueryCardService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();

        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-SOURCE",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Red,
                CardName = 1,
                PlayCost = 2,
                Dp = 2000,
            },
            Location.BattleArea | Location.TopCard);
        var copySourceCharacterId = puzzleHandler.CreateCharacterOnField(player, copiedFromCardId, Location.BattleArea);

        var copySourceCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "COPY-EFFECT",
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Blue,
                CardName = 2,
                PlayCost = 2,
                Dp = 2000,
            },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(copySourceCharacterId)!,
            cardQueryService.GetCardById(copySourceCardId)));
        Assert.Equal(copySourceCardId, characterRepository.Get(copySourceCharacterId)!.TopCard);
        Assert.Equal(copiedFromCardId, Assert.Single(characterRepository.Get(copySourceCharacterId)!.DigivolutionCards));

        var operationRuns = new Counter();
        var copiedAbilityId = abilityService.CreateAbility(copiedFromCardId);
        abilityService.SetAbilityType(copiedAbilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(copiedAbilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(copiedAbilityId, Location.BattleArea);
        abilityService.SetEvent(copiedAbilityId, triggerEvent);
        abilityService.SetCondition(copiedAbilityId, (triggeredAbilityId, card, character, player, reasonAbility, targetCard, targetCharacter) =>
            triggeredAbilityId != copiedAbilityId
            && condition(triggeredAbilityId, card, character, player, reasonAbility, targetCard, targetCharacter));
        abilityService.SetOperation(copiedAbilityId, (_, _, _, _, _, _, _) =>
        {
            operationRuns.Value++;
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(copiedAbilityId, copiedFromCardId);

        var copyAbilityId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetValue(copyAbilityId, (_, _, _, _, _, _) => (int) AbilityTypeModifier.Inherited);
        abilityService.SetCondition(copyAbilityId, copyEffectCondition ?? ((_, _, _, _, _, _, _) => true));
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copySourceCardId);

        appliedEffectService.GetActiveContinuousAbilities();

        return (setup, copySourceCharacterId, copySourceCharacterId, copiedAbilityId, operationRuns);
    }

    private static AbilityId CreateOncePerTurnAbility(
        IAbilityService abilityService,
        IAbilityRepository abilityRepository,
        GameCardId sourceCardId,
        Action operation)
    {
        var abilityId = abilityService.CreateAbility(sourceCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(abilityId, Location.Field);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            operation();
            return Task.FromResult(0);
        });
        abilityRepository.SetActivationLimit(
            abilityId,
            new ActivationCountLimit(1, 1, AbilityCountResetType.Turn, null));
        abilityService.RegisterAbility(abilityId, sourceCardId);
        return abilityId;
    }

    private sealed class Counter
    {
        public int Value { get; set; }
    }

    private sealed class ConditionToggle
    {
        public bool IsActive { get; set; } = true;
    }
}