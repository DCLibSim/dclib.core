namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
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
    [Fact]
    public async Task PreserveOncePerTurnCountWhenCopyAbilityDeactivatesAndReactivates()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var gameMessageService = setup.MockGameMessageService;
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var playerActionService = setup.GetRequiredService<PlayerActionService>();
        var player = new Player(0);
        var copyEffectActive = new ConditionToggle();
        var operationRuns = 0;

        puzzleHandler.InitializeDuelPuzzle();
        gameStateRepository.SetMemory(player, 10);

        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-OPT", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 10, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, copiedFromCardId, Location.BattleArea);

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

        var copySourceCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-OPT-EFFECT", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 11, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var copySourceCharacterId = puzzleHandler.CreateCharacterOnField(player, copySourceCardId, Location.BattleArea);

        var copyAbilityId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.CopyAbilities);
        abilityService.SetCondition(copyAbilityId, (_, _, _, _, _, _, _, _) => copyEffectActive.IsActive);
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copySourceCharacterId);
        
        var copiedGrantedAbilityId = abilityRepository
            .GetAbilitiesRegisteredToHandler(copySourceCharacterId)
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
        appliedEffectService.GetActiveContinuousAbilities().ToList();
        Assert.DoesNotContain(
            await playerActionService.GetOpenGameActions(player),
            action => action is ActivateAbilityAction activate && activate.AbilityId == copiedGrantedAbilityId);

        copyEffectActive.IsActive = true;
        gameStateRepository.IncrementPhaseStep();
        appliedEffectService.GetActiveContinuousAbilities().ToList();

        var actionsAfterReactivation = await playerActionService.GetOpenGameActions(player);
        Assert.DoesNotContain(
            actionsAfterReactivation,
            action => action is ActivateAbilityAction activate && activate.AbilityId == copiedGrantedAbilityId);
        Assert.Equal(1, operationRuns);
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
        var (setup, copySourceCharacterId, destinationCharacterId, copiedAbilityId, operationRuns) =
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
        var appliedEffectService = setup.GetRequiredService<IAppliedEffectService>();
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
            Location.BattleArea | Location.TopCard);
        var copiedFromCharacterId = puzzleHandler.CreateCharacterOnField(
            player,
            copiedFromCardId,
            Location.BattleArea);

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

        var copyAbilityId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.CopyAbilities);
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
        var player = new Player(0);

        puzzleHandler.InitializeDuelPuzzle();

        var copiedFromCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-SOURCE", CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, copiedFromCardId, Location.BattleArea);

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

        var copySourceCardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = "COPY-EFFECT", CardType = CardTypes.Digimon, Colour = Colour.Blue, CardName = 2, PlayCost = 2 },
            Location.BattleArea | Location.TopCard);
        var copySourceCharacterId = puzzleHandler.CreateCharacterOnField(player, copySourceCardId, Location.BattleArea);

        var copyAbilityId = abilityService.CreateAbility(copySourceCardId);
        abilityService.SetAbilityType(copyAbilityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(copyAbilityId, AbilityTypeModifier.Field);
        abilityService.SetLocation(copyAbilityId, Location.BattleArea);
        abilityService.SetTargetLocation(copyAbilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetEffect(copyAbilityId, AppliedEffect.CopyAbilities);
        abilityService.SetCondition(copyAbilityId, copyEffectCondition ?? ((_, _, _, _, _, _, _, _) => true));
        abilityService.SetTarget(copyAbilityId, (_, card, _, _, _) => card == copiedFromCardId);
        abilityService.RegisterAbility(copyAbilityId, copySourceCharacterId);

        appliedEffectService.GetActiveContinuousAbilities().ToList();

        return (setup, copySourceCharacterId, copySourceCharacterId, copiedAbilityId, operationRuns);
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
