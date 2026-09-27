namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.AtomicActions;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Services;
using DCLib.Core.Rules.StateServices;
using NSubstitute;
using Xunit;

public class CopiedAbilitiesShould
{
    // [Fact]
    // public void ReRegistersDuplicatedAbilityToSameHandlerWhenTypeModifierChanges()
    // {
    //     var setup = PuzzleHandlerMockCreation.Create();
    //     var puzzleHandler = setup.PuzzleHandler;
    //     var abilityService = setup.GetRequiredService<IAbilityService>();
    //     var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
    //     var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
    //     var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
    //     var player = new Player(0);
    //     var duplicatedModifier = AbilityTypeModifier.Inherited;
    //
    //     puzzleHandler.InitializeDuelPuzzle();
    //     var copiedFromCardId = puzzleHandler.AddCardToLocation(
    //         player,
    //         new Card { SetId = "DUPLICATE-MODIFIER-SOURCE", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 9, PlayCost = 2 },
    //         Location.BattleArea | Location.TopCard);
    //     puzzleHandler.CreateCharacterOnField(player, copiedFromCardId, Location.BattleArea);
    //     var sourceAbilityId = abilityService.CreateAbility(copiedFromCardId);
    //     abilityService.SetAbilityType(sourceAbilityId, AbilityType.Activated);
    //     abilityService.SetAbilityTypeModifier(sourceAbilityId, AbilityTypeModifier.Character);
    //     abilityService.SetLocation(sourceAbilityId, Location.BattleArea);
    //     abilityService.SetCondition(sourceAbilityId, (_, _, _, _, _, _, _, _) => true);
    //     abilityService.SetActivation(sourceAbilityId, (_, _, _, _, _, _, _, _) => true);
    //     abilityService.SetOperation(sourceAbilityId, (_, _, _, _, _, _, _) => 0);
    //     abilityService.RegisterAbility(sourceAbilityId, copiedFromCardId);
    //
    //     var destinationCardId = puzzleHandler.AddCardToLocation(
    //         player,
    //         new Card { SetId = "DUPLICATE-MODIFIER-TARGET", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 10, PlayCost = 2 },
    //         Location.BattleArea | Location.TopCard);
    //     var destinationCharacterId = puzzleHandler.CreateCharacterOnField(player, destinationCardId, Location.BattleArea);
    //     var duplicateAbilityId = abilityService.CreateAbility(destinationCardId);
    //     abilityService.SetAbilityType(duplicateAbilityId, AbilityType.Continuous);
    //     abilityService.SetAbilityTypeModifier(duplicateAbilityId, AbilityTypeModifier.Field);
    //     abilityService.SetLocation(duplicateAbilityId, Location.BattleArea);
    //     abilityService.SetTargetLocation(duplicateAbilityId, Location.BattleArea, Location.Unknown);
    //     abilityService.SetEffect(duplicateAbilityId, AppliedEffect.DuplicateAsStackAbility);
    //     abilityService.SetCondition(duplicateAbilityId, (_, _, _, _, _, _, _, _) => true);
    //     abilityService.SetTarget(duplicateAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
    //     abilityService.SetValue(duplicateAbilityId, (_, _, _, _, _) => (int) duplicatedModifier);
    //     abilityService.RegisterAbility(duplicateAbilityId, destinationCharacterId);
    //
    //     appliedEffectService.GetActiveContinuousAbilities();
    //     var initialDuplicate = Assert.Single(
    //         abilityRepository.GetAbilitiesRegisteredToHandler(destinationCharacterId),
    //         ability => ability.OriginalSource == copiedFromCardId);
    //     Assert.Equal(AbilityTypeModifier.Inherited, initialDuplicate.AbilityTypeModifier);
    //
    //     duplicatedModifier = AbilityTypeModifier.Link;
    //     gameStateRepository.IncrementPhaseStep();
    //     appliedEffectService.GetActiveContinuousAbilities();
    //
    //     var updatedDuplicate = Assert.Single(
    //         abilityRepository.GetAbilitiesRegisteredToHandler(destinationCharacterId),
    //         ability => ability.OriginalSource == copiedFromCardId);
    //     Assert.Equal(initialDuplicate.AbilityIdentifier, updatedDuplicate.AbilityIdentifier);
    //     Assert.Equal(destinationCharacterId, updatedDuplicate.Handler.Value);
    //     Assert.Equal(AbilityTypeModifier.Link, updatedDuplicate.AbilityTypeModifier);
    // }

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
        var cardQueryService = setup.GetRequiredService<ICardQueryService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        setup.GetRequiredService<PlayerActionService>();
        var player = new Player(0);
        var copyEffectActive = new ConditionToggle();
        var operationRuns = 0;

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);

        var copySourceCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-OPT", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 11, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var copySourceCharacterId = puzzleHandler.CreateCharacterOnField(player, copySourceCardId, Location.BattleArea);

        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-OPT-SOURCE", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 10, PlayCost = 2 },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(copySourceCharacterId)!,
            cardQueryService.GetCardById(copiedFromCardId)));

        var copiedAbilityId = abilityService.CreateAbility(copiedFromCardId);
        abilityService.SetAbilityType(copiedAbilityId, AbilityType.Activated);
        abilityService.SetAbilityTypeModifier(copiedAbilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(copiedAbilityId, Location.BattleArea);
        abilityService.SetCondition(copiedAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetActivation(copiedAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(copiedAbilityId, (_, _, _, _, _, _, _) =>
        {
            operationRuns++;
            return 0;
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
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _, _) => copyEffectActive.IsActive);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copySourceCharacterId);
        
        // We need the copied ability id, so we should refresh the list before-hand.
        appliedEffectService.GetActiveContinuousAbilities();
        var copiedGrantedAbilityId = abilityRepository
            .GetAbilitiesRegisteredToOriginalHandler(copySourceCardId)
            .Single(ability => ability.AbilityIdentifier != copyAbilityId)
            .AbilityIdentifier;

        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                return actions.OfType<ActivateAbilityAction>()
                    .FirstOrDefault(action => action.AbilityId == copiedGrantedAbilityId)
                    ?? actions.First();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        await puzzleHandler.HandleAsync();
        Assert.Equal(1, operationRuns);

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
    public async Task PreserveOncePerTurnCountWhenTopCardCopyAbilityReturnsAfterDigivolution()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);
        var sourceCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-TOP", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 20, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var sourceCharacterId = puzzleHandler.CreateCharacterOnField(player, sourceCardId, Location.BattleArea);

        var copiedCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-TOP-SOURCE", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 21, PlayCost = 2 },
            Location.Hand);
        Assert.True(setup.GetRequiredService<MoveZoneService>().DigivolveCharacter(
            characterRepository.Get(sourceCharacterId)!,
            setup.GetRequiredService<ICardQueryService>().GetCardById(copiedCardId)));
        var operationRuns = 0;
        var copiedAbilityId = CreateOncePerTurnAbility(abilityService, abilityRepository, copiedCardId, () => operationRuns++);

        var copyAbilityId = abilityService.CreateAbility(sourceCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedCardId);
        abilityService.RegisterAbility(copyAbilityId, sourceCardId);

        appliedEffectService.GetActiveContinuousAbilities();
        var copiedGrantId = abilityRepository.GetAbilitiesRegisteredToOriginalHandler(sourceCardId)
            .Single(a => a.AbilityIdentifier != copyAbilityId)
            .AbilityIdentifier;
        IEnumerable<IGameStateAction> offeredActions = [];
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                offeredActions = actions.ToArray();
                return actions.OfType<ActivateAbilityAction>()
                    .FirstOrDefault(action => action.AbilityId == copiedGrantId) as IGameStateAction
                    ?? new PassTurnAction();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ActivateAbilityAction activateAction
            && activateAction.AbilityId == copiedGrantId);
        Assert.Equal(1, operationRuns);

        var newTopCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-TOP-NEW", CardType = CardTypes.Digimon, Colour = Colour.Green, CardName = 22, PlayCost = 2 },
            Location.Hand);
        var sourceCharacter = characterRepository.Get(sourceCharacterId)!;
        Assert.True(setup.GetRequiredService<MoveZoneService>().DigivolveCharacter(
            sourceCharacter,
            setup.GetRequiredService<ICardQueryService>().GetCardById(newTopCardId)));
        appliedEffectService.GetActiveContinuousAbilities();
        Assert.Null(abilityRepository.GetRegisteredAbilityById(copiedGrantId));

        Assert.NotNull(characterRepository.RemoveTopCard(sourceCharacterId));
        appliedEffectService.GetActiveContinuousAbilities();

        var reactivatedGrant = abilityRepository.GetRegisteredAbilityById(copiedGrantId);
        Assert.NotNull(reactivatedGrant);
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ActivateAbilityAction activateAction
            && activateAction.AbilityId == copiedGrantId);
        Assert.Equal(1, operationRuns);
        _ = copiedAbilityId;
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
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var player = new Player(0);
        const int nthDigivolutionCardIndex = 1;

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);
        var topCardId = puzzleHandler.AddCardToLocation(player,
            new Card { SetId = "COPY-NTH-TOP", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 30, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var firstCardId = puzzleHandler.AddCardToLocation(player,
            new Card { SetId = "COPY-NTH-FIRST", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 31, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var secondCardId = puzzleHandler.AddCardToLocation(player,
            new Card { SetId = "COPY-NTH-SECOND", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 32, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, topCardId, Location.BattleArea);
        Assert.True(characterRepository.AddTopDigivolutionCard(characterId, firstCardId));
        Assert.True(characterRepository.AddTopDigivolutionCard(characterId, secondCardId));
        Assert.True(gameFieldRepository.MoveCard(firstCardId, Location.BattleArea | Location.DigivolutionCard));
        Assert.True(gameFieldRepository.MoveCard(secondCardId, Location.BattleArea | Location.DigivolutionCard));

        var operationRuns = 0;
        CreateOncePerTurnAbility(abilityService, abilityRepository, firstCardId, () => operationRuns++);
        var replacementCardId = puzzleHandler.AddCardToLocation(player,
            new Card { SetId = "COPY-NTH-REPLACEMENT", CardType = CardTypes.Digimon, Colour = Colour.Green, CardName = 33, PlayCost = 2 },
            Location.Hand);
        CreateOncePerTurnAbility(abilityService, abilityRepository, replacementCardId, () => { });
        var copyAbilityId = abilityService.CreateAbility(topCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.Field, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) =>
        {
            var currentCharacter = characterRepository.Get(characterId);
            return currentCharacter is not null
                && card == currentCharacter.DigivolutionCards[nthDigivolutionCardIndex];
        });
        abilityService.RegisterAbility(copyAbilityId, characterId);

        appliedEffectService.GetActiveContinuousAbilities();
        var character = characterRepository.Get(characterId)
            ?? throw new InvalidOperationException($"Character {characterId} was not found.");
        var nthDigivolutionCard = character.DigivolutionCards[nthDigivolutionCardIndex];
        var oldGrantId = abilityRepository.GetAbilitiesRegisteredToOriginalHandler(topCardId)
            .Single(a => a.OriginalSource == nthDigivolutionCard)
            .AbilityIdentifier;
        IEnumerable<IGameStateAction> offeredActions = [];
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                offeredActions = actions.ToArray();
                return actions.OfType<ActivateAbilityAction>()
                    .FirstOrDefault(action => action.AbilityId == oldGrantId) as IGameStateAction
                    ?? new PassTurnAction();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ActivateAbilityAction activateAction
            && activateAction.AbilityId == oldGrantId);
        Assert.Equal(1, operationRuns);

        character = characterRepository.Get(characterId)!;
        nthDigivolutionCard = character.DigivolutionCards[nthDigivolutionCardIndex];
        Assert.True(characterRepository.RemoveDigivolutionCard(characterId, nthDigivolutionCard));
        gameFieldRepository.MoveCard(nthDigivolutionCard, Location.Hand);
        Assert.True(characterRepository.AddBottomDigivolutionCard(characterId, replacementCardId));
        Assert.True(gameFieldRepository.MoveCard(replacementCardId, Location.BattleArea | Location.DigivolutionCard));
        appliedEffectService.GetActiveContinuousAbilities();

        var replacementGrantId = abilityRepository.GetAbilitiesRegisteredToOriginalHandler(topCardId)
            .Single(a => a.OriginalSource == replacementCardId)
            .AbilityIdentifier;
        Assert.NotEqual(oldGrantId, replacementGrantId);

        Assert.True(characterRepository.RemoveDigivolutionCard(characterId, replacementCardId));
        gameFieldRepository.MoveCard(replacementCardId, Location.Hand);
        Assert.True(characterRepository.AddBottomDigivolutionCard(characterId, nthDigivolutionCard));
        Assert.True(gameFieldRepository.MoveCard(nthDigivolutionCard, Location.BattleArea | Location.DigivolutionCard));
        appliedEffectService.GetActiveContinuousAbilities();

        var reactivatedGrant = abilityRepository.GetAbilitiesRegisteredToOriginalHandler(topCardId)
            .Single(a => a.OriginalSource == nthDigivolutionCard);
        Assert.Equal(oldGrantId, reactivatedGrant.AbilityIdentifier);
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ActivateAbilityAction activateAction
            && activateAction.AbilityId == oldGrantId);
        Assert.Equal(1, operationRuns);
    }

    [Fact]
    public async Task ResetOncePerTurnCountWhenTrashedDigivolutionCardReturns()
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
        var cardQueryService = setup.GetRequiredService<ICardQueryService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);
        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-TRASHED-DIGIVOLUTION", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 34, PlayCost = 2 },
            Location.Hand);
        var sourceTopCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-TRASHED-DIGIVOLUTION-TOP", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 35, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, sourceTopCardId, Location.BattleArea);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(copiedFromCardId)));

        var operationRuns = 0;
        CreateOncePerTurnAbility(abilityService, abilityRepository, copiedFromCardId, () => operationRuns++);

        var copyAbilityId = abilityService.CreateAbility(sourceTopCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, characterId);

        appliedEffectService.GetActiveContinuousAbilities();
        var copiedGrant = abilityRepository.GetAbilitiesRegisteredToOriginalHandler(sourceTopCardId)
            .Single(ability => ability.OriginalSource == copiedFromCardId);
        var copiedFromCard = cardQueryService.GetCardById(copiedFromCardId);
        var originalFieldId = copiedFromCard.FieldId;
        IEnumerable<IGameStateAction> offeredActions = [];
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                offeredActions = actions.ToArray();
                return actions.OfType<ActivateAbilityAction>()
                    .FirstOrDefault(action => action.AbilityId == copiedGrant.AbilityIdentifier) as IGameStateAction
                    ?? new PassTurnAction();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ActivateAbilityAction activateAction
            && activateAction.AbilityId == copiedGrant.AbilityIdentifier);
        Assert.Equal(1, operationRuns);

        Assert.Equal(1, moveZoneService.TrashCards([copiedFromCard]));
        Assert.NotEqual(originalFieldId, copiedFromCard.FieldId);
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.Equal(1, moveZoneService.AddToHand([copiedFromCard]));
        var handFieldId = copiedFromCard.FieldId;
        Assert.NotEqual(originalFieldId, handFieldId);
        Assert.True(moveZoneService.DigivolveCharacter(characterRepository.Get(characterId)!, copiedFromCard));
        Assert.NotEqual(handFieldId, copiedFromCard.FieldId);
        appliedEffectService.GetActiveContinuousAbilities();

        var returnedGrant = abilityRepository.GetAbilitiesRegisteredToOriginalHandler(sourceTopCardId)
            .Single(ability => ability.OriginalSource == copiedFromCardId);
        Assert.NotEqual(copiedGrant.AbilityIdentifier, returnedGrant.AbilityIdentifier);
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ActivateAbilityAction activateAction
            && activateAction.AbilityId == copiedGrant.AbilityIdentifier);
        Assert.Equal(2, operationRuns);
    }

    [Fact]
    public async Task ResetOncePerTurnCountWhenDedigivolvedTopCardReturns()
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
        var cardQueryService = setup.GetRequiredService<ICardQueryService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);
        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-DEDIGIVOLVE-SOURCE", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 37, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, copiedFromCardId, Location.BattleArea);
        var operationRuns = 0;
        CreateOncePerTurnAbility(abilityService, abilityRepository, copiedFromCardId, () =>
        {
            operationRuns++;
        });

        var destinationCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-DEDIGIVOLVE-TOP", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 38, PlayCost = 2 },
            Location.Hand);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(destinationCardId)));

        var originalFieldId = cardQueryService.GetCardById(destinationCardId).FieldId;
        var copyAbilityId = abilityService.CreateAbility(destinationCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Field | AbilityTypeModifier.Character);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.Field, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, destinationCardId);

        appliedEffectService.GetActiveContinuousAbilities();
        var copiedGrant = abilityRepository.GetAbilitiesRegisteredToOriginalHandler(destinationCardId)
            .Single(ability => ability.OriginalSource == copiedFromCardId);
        IEnumerable<IGameStateAction> offeredActions = [];
        gameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1);
                offeredActions = actions.ToArray();
                return actions.OfType<ActivateAbilityAction>().FirstOrDefault() as IGameStateAction
                    ?? new PassTurnAction();
            });

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ActivateAbilityAction activateAction
            && activateAction.AbilityId == copiedGrant.AbilityIdentifier);
        Assert.Equal(1, operationRuns);

        Assert.Equal(destinationCardId, characterRepository.RemoveTopCard(characterId));
        Assert.Equal(1, moveZoneService.TrashCards([cardQueryService.GetCardById(destinationCardId)]));
        var trashFieldId = cardQueryService.GetCardById(destinationCardId).FieldId;
        Assert.NotEqual(originalFieldId, trashFieldId);
        appliedEffectService.GetActiveContinuousAbilities();

        Assert.Equal(1, moveZoneService.AddToHand([cardQueryService.GetCardById(destinationCardId)]));
        var handFieldId = cardQueryService.GetCardById(destinationCardId).FieldId;
        Assert.NotEqual(trashFieldId, handFieldId);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(characterId)!,
            cardQueryService.GetCardById(destinationCardId)));
        Assert.NotEqual(handFieldId, cardQueryService.GetCardById(destinationCardId).FieldId);
        appliedEffectService.GetActiveContinuousAbilities();

        var returnedGrant = abilityRepository.GetAbilitiesRegisteredToOriginalHandler(destinationCardId)
            .Single(ability => ability.OriginalSource == copiedFromCardId);
        Assert.NotEqual(copiedGrant.AbilityIdentifier, returnedGrant.AbilityIdentifier);
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        await puzzleHandler.HandleAsync();
        Assert.Contains(offeredActions, action => action is ActivateAbilityAction activateAction
            && activateAction.AbilityId == returnedGrant.AbilityIdentifier);
        Assert.Equal(2, operationRuns);
    }

    [Fact]
    public void DoesNotTriggerCopiedAbilityWhenItsConditionIsFalse()
    {
        var (setup, _, destinationCharacterId, copiedAbilityId, _) = CreateCopiedTriggeredAbilityScenario(
            condition: (_, _, _, _, _, _, _, _) => false,
            triggerEvent: TriggerEvent.Digivolved);
        var triggerService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        var triggered = triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Digivolved,
            TargetCharacters = [destinationCharacterId],
            EventReason = Reason.None
        });

        Assert.DoesNotContain(triggered, ability => ability.AbilityIdentifier == copiedAbilityId);
    }

    [Fact]
    public void DoesNotTriggerCopiedAbilityForAnotherEvent()
    {
        var (setup, _, destinationCharacterId, copiedAbilityId, _) = CreateCopiedTriggeredAbilityScenario(
            condition: (_, _, _, _, _, _, _, _) => true,
            triggerEvent: TriggerEvent.Digivolved);
        var triggerService = setup.GetRequiredService<ITriggeredAbilityStackService>();

        var triggered = triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Played,
            TargetCharacters = [destinationCharacterId],
            EventReason = Reason.None
        });

        Assert.DoesNotContain(triggered, ability => ability.AbilityIdentifier == copiedAbilityId);
    }

    [Fact]
    public async Task DoesNotActivateCopiedTriggerWhenCopySourceLeavesBeforeResolution()
    {
        var (setup, copySourceCharacterId, destinationCharacterId, _, operationRuns) =
            CreateCopiedTriggeredAbilityScenario(
                condition: (_, _, _, _, _, _, _, _) => true,
                triggerEvent: TriggerEvent.Digivolved);
        var triggerService = setup.GetRequiredService<ITriggeredAbilityStackService>();
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();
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

        triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Digivolved,
            TargetCharacters = [destinationCharacterId],
            EventReason = Reason.None
        });
        triggerService.AddTriggerClusterToAbilityStack();
        gameFieldRepository.MoveCharacter(copySourceCharacterId, Location.BreedingArea);

        await setup.PuzzleHandler.HandleAsync();

        Assert.Equal(0, operationRuns.Value);
    }

    [Fact]
    public async Task DoesNotActivateCopiedTriggerWhenCopyEffectStopsApplyingBeforeResolution()
    {
        var copyEffectActive = new ConditionToggle();
        var (setup, _, destinationCharacterId, _, operationRuns) =
            CreateCopiedTriggeredAbilityScenario(
                condition: (_, _, _, _, _, _, _, _) => true,
                triggerEvent: TriggerEvent.Digivolved,
                copyEffectCondition: (_, _, _, _, _, _, _, _) => copyEffectActive.IsActive);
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

        triggerService.AddTriggeredAbilitiesToCluster(new EventProperties
        {
            TriggerEvent = TriggerEvent.Digivolved,
            TargetCharacters = [destinationCharacterId],
            EventReason = Reason.None
        });
        triggerService.AddTriggerClusterToAbilityStack();

        copyEffectActive.IsActive = false;
        gameStateRepository.IncrementPhaseStep();

        await setup.PuzzleHandler.HandleAsync();

        Assert.Equal(0, operationRuns.Value);
    }

    [Fact]
    public async Task CopyTriggeredAbilityFromTopCardAndTriggerItOnDestinationCharacter()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var characterRepository = setup.GetRequiredService<IGameCharacterRepository>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var gameplayService = setup.GetRequiredService<GameplayService>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var cardQueryService = setup.GetRequiredService<ICardQueryService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);

        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "BT1-COPY-SOURCE",
                CardType = CardTypes.Digimon,
                Colour = Colour.Red,
                CardName = 1,
                PlayCost = 2
            },
            Location.Hand);

        var copySourceCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "BT1-COPY-EFFECT",
                CardType = CardTypes.Digimon,
                Colour = Colour.Blue,
                CardName = 2,
                PlayCost = 2
            },
            Location.BattleArea | Location.TopCard);
        var copySourceCharacterId = puzzleHandler.CreateCharacterOnField(
            player,
            copySourceCardId,
            Location.BattleArea);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(copySourceCharacterId)!,
            cardQueryService.GetCardById(copiedFromCardId)));

        var operationRuns = 0;
        var copiedTriggerId = abilityService.CreateAbility(copiedFromCardId);
        abilityService.SetAbilityType(copiedTriggerId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(copiedTriggerId, AbilityTypeModifier.Character);
        abilityService.SetLocation(copiedTriggerId, Location.BattleArea);
        abilityService.SetEvent(copiedTriggerId, TriggerEvent.Digivolved);
        abilityService.SetCondition(copiedTriggerId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(copiedTriggerId, (_, _, _, _, _, _, _) =>
        {
            operationRuns++;
            return 0;
        });
        abilityService.RegisterAbility(copiedTriggerId, copiedFromCardId);

        var copyAbilityId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copySourceCharacterId);

        var digivolutionCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card
            {
                SetId = "BT1-COPY-TRIGGER",
                CardType = CardTypes.Digimon,
                Colour = Colour.Green,
                CardName = 3,
                PlayCost = 1
            },
            Location.Hand);
        var digivolveAbilityId = abilityService.CreateAbility(digivolutionCardId);
        abilityService.SetAbilityType(digivolveAbilityId, AbilityType.Digivolve);
        abilityService.SetEffect(digivolveAbilityId, AppliedEffect.Digivolve);
        abilityService.SetCondition(digivolveAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetTarget(digivolveAbilityId, (_, _, character, _, _) => character == copySourceCharacterId);
        abilityService.SetValue(digivolveAbilityId, (_, _, _, _, _) => 1);
        abilityService.RegisterAbility(digivolveAbilityId, digivolutionCardId);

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

        appliedEffectService.GetActiveContinuousAbilities();

        var copiedCharacter = characterRepository.Get(copySourceCharacterId)
            ?? throw new InvalidOperationException("Copy destination character was not found.");
        var digivolutionCard = setup.GetRequiredService<ICardQueryService>().GetCardById(digivolutionCardId);
        var digivolveAbility = abilityRepository.GetRegisteredAbilityById(digivolveAbilityId)
            ?? throw new InvalidOperationException("Digivolution ability was not found.");

        Assert.True(gameplayService.DigivolveCard(copiedCharacter, digivolutionCard, digivolveAbility, player));
        await puzzleHandler.HandleAsync();
        await puzzleHandler.HandleAsync();

        Assert.Equal(1, operationRuns);
    }

    private static (PuzzleHandlerMockCreation Setup, GameCharacterId CopySourceCharacterId, GameCharacterId DestinationCharacterId, AbilityId CopiedAbilityId, Counter OperationRuns)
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
        var cardQueryService = setup.GetRequiredService<ICardQueryService>();
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();

        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-SOURCE", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 2 },
            Location.Hand);

        var copySourceCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-EFFECT", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 2, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var copySourceCharacterId = puzzleHandler.CreateCharacterOnField(player, copySourceCardId, Location.BattleArea);
        Assert.True(moveZoneService.DigivolveCharacter(
            characterRepository.Get(copySourceCharacterId)!,
            cardQueryService.GetCardById(copiedFromCardId)));

        var operationRuns = new Counter();
        var copiedAbilityId = abilityService.CreateAbility(copiedFromCardId);
        abilityService.SetAbilityType(copiedAbilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(copiedAbilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(copiedAbilityId, Location.BattleArea);
        abilityService.SetEvent(copiedAbilityId, triggerEvent);
        abilityService.SetCondition(copiedAbilityId, condition);
        abilityService.SetOperation(copiedAbilityId, (_, _, _, _, _, _, _) =>
        {
            operationRuns.Value++;
            return 0;
        });
        abilityService.RegisterAbility(copiedAbilityId, copiedFromCardId);

        var copyAbilityId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Character | AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.DigivolutionCard, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.DuplicateAsStackAbility);
        abilityService.SetCondition(copyAbilityId, copyEffectCondition ?? ((_, _, _, _, _, _, _, _) => true));
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copySourceCharacterId);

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
        abilityService.SetAbilityType(abilityId, AbilityType.Activated);
        abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Character);
        abilityService.SetLocation(abilityId, Location.Field);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetActivation(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            operation();
            return 0;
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
