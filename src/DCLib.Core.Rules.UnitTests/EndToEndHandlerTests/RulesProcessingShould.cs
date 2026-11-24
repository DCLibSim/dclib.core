namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Services.AbilityService;
using AtomicActions.Character;
using AtomicActions.Move;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedQueryServices.Characters;
using Mocking;
using NSubstitute;
using Rules.Repositories.AbilityRepository;
using Xunit;

public class RulesProcessingShould
{
    [Fact]
    public async Task TamerWithZeroDp_RemainsInTheBattleArea()
    {
        // Requirement: Tamers are not deleted for having 0 DP.
        var scenario = CreateScenario(CreateCard("TAMER-ZERO-DP", CardTypes.Tamer, 0));

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.Contains(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.DoesNotContain(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
    }

    [Fact]
    public async Task DigimonWithZeroDp_IsDeletedAndTriggersOnDeletion()
    {
        // Requirement: A Digimon with 0 DP is deleted and its [On Deletion] effect triggers.
        var scenario = CreateScenario(CreateCard("DIGIMON-ZERO-DP", CardTypes.Digimon, 0));
        var operationRuns = 0;
        RegisterDeletedAbility(scenario, () => operationRuns++);
        scenario.Setup.MockGameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(
                callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
        Assert.Contains(scenario.DeletedAbilityId!.Value,
            scenario.Setup.GetRequiredService<ITriggeredAbilityStackService>()
                .GetTriggeredAbilitiesToActivate().Abilities
                .Select(ability => ability.AbilityIdentifier));

        await scenario.Setup.PuzzleHandler.HandleAsync();
        Assert.Equal(1, operationRuns);
    }

    [Fact]
    public async Task DigiEggWithoutDp_IsTrashedWithoutTriggeringOnDeletion()
    {
        // Requirement: A Digi-Egg with no DP is trashed and does not trigger [On Deletion].
        var scenario = CreateScenario(CreateCard("DIGI-EGG-NO-DP", CardTypes.DigiEgg, -1));
        var operationRuns = 0;
        RegisterDeletedAbility(scenario, () => operationRuns++);

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
        Assert.Empty(scenario.Setup.GetRequiredService<ITriggeredAbilityStackService>()
            .GetTriggeredAbilitiesToActivate().Abilities);
        Assert.Equal(0, operationRuns);
    }

    [Fact]
    public async Task DigiEggWithoutDpInBreedingArea_IsNotTrashed()
    {
        // Requirement: A Digi-Egg with no DP remains in the Breeding Area during rules processing.
        var scenario = CreateScenario(
            CreateCard("DIGI-EGG-BREEDING-NO-DP", CardTypes.DigiEgg, -1),
            Location.BreedingArea);

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.Contains(scenario.CharacterId, fieldRepository.GetCharactersInBreedingArea(new Player(0)));
        Assert.DoesNotContain(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
    }

    [Fact]
    public async Task OptionInTheBattleArea_IsTrashed()
    {
        // Requirement: An Option card placed in the Battle Area is trashed by rules processing.
        var scenario = CreateScenario(CreateCard("OPTION-IN-BATTLE-AREA", CardTypes.Option, -1));

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
    }

    [Fact]
    public async Task DigiEggWithCreatedDp_IsNotTrashed()
    {
        // Requirement: Creating DP for a Digi-Egg with no original DP keeps it in the Battle Area.
        var scenario = CreateScenario(CreateCard("DIGI-EGG-CREATE-DP", CardTypes.DigiEgg, -1));
        RegisterContinuousEffect(scenario, AppliedEffect.CreateOriginalDp, 1000);

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.Contains(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.DoesNotContain(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
    }

    [Fact]
    public async Task DigiEggWithChangedDp_IsTrashedWhenItHasNoOriginalDp()
    {
        // Requirement: Changing DP does not give a Digi-Egg original DP when it has none.
        var scenario = CreateScenario(CreateCard("DIGI-EGG-CHANGE-DP", CardTypes.DigiEgg, -1));
        RegisterContinuousEffect(scenario, AppliedEffect.ChangeOriginalDp, 1000);
        RegisterDeletedAbility(scenario, () => { });

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
        AssertNoDeletionTrigger(scenario);
    }

    [Fact]
    public async Task TamerTreatedAsDigimonWithoutDp_IsTrashed()
    {
        // Requirement: A Tamer treated as a Digimon must have DP or be trashed.
        var scenario = CreateScenario(CreateCard("TAMER-DIGIMON-NO-DP", CardTypes.Tamer, -1));
        RegisterContinuousEffect(scenario, AppliedEffect.AddCardTypes, (int)CardTypes.Digimon);
        RegisterDeletedAbility(scenario, () => { });

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
        AssertNoDeletionTrigger(scenario);
    }

    [Fact]
    public async Task TamerTreatedAsDigimonWithCreatedDp_IsNotTrashed()
    {
        // Requirement: Creating DP lets a Tamer treated as a Digimon remain in play.
        var scenario = CreateScenario(CreateCard("TAMER-DIGIMON-CREATE-DP", CardTypes.Tamer, -1));
        RegisterContinuousEffect(scenario, AppliedEffect.AddCardTypes, (int)CardTypes.Digimon);
        RegisterContinuousEffect(scenario, AppliedEffect.CreateOriginalDp, 1000);

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.Contains(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.DoesNotContain(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
    }

    [Fact]
    public async Task TamerTreatedAsDigimonWithCreatedDpReducedToZero_IsDeleted()
    {
        // Requirement: A Tamer treated as a Digimon survives with created DP, then is deleted when reduced to 0.
        var scenario = CreateScenario(CreateCard("TAMER-DIGIMON-DP-ZERO", CardTypes.Tamer, -1));
        RegisterContinuousEffect(scenario, AppliedEffect.AddCardTypes, (int)CardTypes.Digimon);
        RegisterContinuousEffect(scenario, AppliedEffect.CreateOriginalDp, 1000);
        RegisterContinuousEffect(scenario, AppliedEffect.UpdateDp, -1000);
        RegisterDeletedAbility(scenario, () => { });

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
        AssertDeletionTriggerQueued(scenario);
    }

    [Fact]
    public async Task TamerTreatedAsDigimonWithChangedDpButNoOriginalDp_IsTrashed()
    {
        // Requirement: Changing DP does not give a Tamer treated as a Digimon original DP.
        var scenario = CreateScenario(CreateCard("TAMER-DIGIMON-CHANGE-DP", CardTypes.Tamer, -1));
        RegisterContinuousEffect(scenario, AppliedEffect.AddCardTypes, (int)CardTypes.Digimon);
        RegisterContinuousEffect(scenario, AppliedEffect.ChangeOriginalDp, 1000);
        RegisterDeletedAbility(scenario, () => { });

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
        AssertNoDeletionTrigger(scenario);
    }

    [Fact]
    public async Task DigimonReducedToZeroDp_IsDeleted()
    {
        // Requirement: A DP-reduction effect that brings a Digimon to 0 DP deletes it.
        var scenario = CreateScenario(CreateCard("DIGIMON-UPDATE-DP-ZERO", CardTypes.Digimon, 1000));
        RegisterContinuousEffect(scenario, AppliedEffect.UpdateDp, -1000);
        RegisterDeletedAbility(scenario, () => { });

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
        AssertDeletionTriggerQueued(scenario);
    }

    [Fact]
    public async Task DigimonWithMinimumDp_IsNotDeletedByDpReduction()
    {
        // Requirement: A minimum-DP effect prevents an otherwise lethal DP reduction.
        var scenario = CreateScenario(CreateCard("DIGIMON-MINIMUM-DP", CardTypes.Digimon, 1000));
        RegisterContinuousEffect(scenario, AppliedEffect.UpdateDp, -1000);
        RegisterContinuousEffect(scenario, AppliedEffect.SetMinimumDp, 1000);

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        var characterService = scenario.Setup.GetRequiredService<IQueryCharacterService>();
        Assert.Contains(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.DoesNotContain(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
        Assert.Equal(1000, characterService.GetDp(characterService.GetCharacter(scenario.CharacterId)!));
    }

    [Fact]
    public async Task DigimonReducedBelowZeroDp_IsClampedToZeroAndDeleted()
    {
        // Requirement: DP cannot fall below 0, and reaching 0 deletes the Digimon.
        var scenario = CreateScenario(CreateCard("DIGIMON-UPDATE-DP-BELOW-ZERO", CardTypes.Digimon, 1000));
        RegisterContinuousEffect(scenario, AppliedEffect.UpdateDp, -2000);

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
    }

    [Fact]
    public async Task DigimonWithChangedOriginalDp_RemainsWithTheChangedValue()
    {
        // Requirement: Change DP changes an existing original DP value.
        var scenario = CreateScenario(CreateCard("DIGIMON-CHANGE-ORIGINAL-DP", CardTypes.Digimon, 2000));
        RegisterContinuousEffect(scenario, AppliedEffect.ChangeOriginalDp, 1000);

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        var characterService = scenario.Setup.GetRequiredService<IQueryCharacterService>();
        Assert.Contains(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Equal(1000, characterService.GetDp(characterService.GetCharacter(scenario.CharacterId)!));
    }

    [Fact]
    public async Task DigiEggWithZeroCreatedDp_IsDeletedRatherThanTrashed()
    {
        // Requirement: Creating 0 DP gives a Digi-Egg DP, so it is deleted rather than trashed for missing DP.
        var scenario = CreateScenario(CreateCard("DIGI-EGG-CREATE-ZERO-DP", CardTypes.DigiEgg, -1));
        RegisterContinuousEffect(scenario, AppliedEffect.CreateOriginalDp, 0);
        RegisterDeletedAbility(scenario, () => { });

        await ProcessRules(scenario);

        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        var (_, triggeredAbilities) = scenario.Setup.GetRequiredService<ITriggeredAbilityStackService>()
            .GetTriggeredAbilitiesToActivate();
        Assert.DoesNotContain(scenario.CharacterId, fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardId, fieldRepository.GetCardsInTrash(new Player(0)));
        Assert.Contains(scenario.DeletedAbilityId!.Value,
            triggeredAbilities.Select(ability => ability.AbilityIdentifier));
    }

    [Fact]
    public async Task DeletionsFromOneOperation_TriggerInOneClusterWithTheirOwnEvents()
    {
        // Requirement: One effect's operation can delete one character and reduce a different
        // character to 0 DP; both [On Deletion] effects must share a cluster with distinct events.
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();

        var (reducedDpCardId, reducedDpCharacterId) = CreateDigimon(setup, player, "RULES-EVENT-DP", 1000);
        var (movedCardId, movedCharacterId) = CreateDigimon(setup, player, "RULES-EVENT-MOVE", 1000);
        var (effectCardId, effectCharacterId) = CreateDigimon(setup, player, "RULES-EVENT-EFFECT", 1000);

        var observedDeletionEvents = new List<(AbilityId AbilityId, TriggerEvent? Event, GameCharacterId[] Targets)>();
        var firstDeletedAbility = RegisterDeletionEventObserver(
            abilityService,
            (reducedDpCardId, reducedDpCharacterId),
            observedDeletionEvents);
        var secondDeletedAbility = RegisterDeletionEventObserver(
            abilityService,
            (movedCardId, movedCharacterId),
            observedDeletionEvents);

        var effectAbilityId = abilityService.CreateAbility(effectCardId);
        abilityService.SetAbilityType(effectAbilityId, AbilityType.Manual);
        abilityService.SetLocation(effectAbilityId, Location.BattleArea);
        abilityService.SetActivation(effectAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(effectAbilityId, (_, _, _, _, _, _, _) =>
        {
            // The activated effect applies -DP to one Digimon and performs Move (Deletion)
            // on a different Digimon as part of this same operation.
            var updateDpAbilityId = abilityService.CreateAbility(reducedDpCardId);
            abilityService.SetAbilityType(updateDpAbilityId, AbilityType.Continuous);
            abilityService.SetLocation(updateDpAbilityId, Location.BattleArea);
            abilityService.SetEffect(updateDpAbilityId, AppliedEffect.UpdateDp);
            abilityService.SetCondition(updateDpAbilityId, (_, _, _, _, _, _, _, _) => true);
            abilityService.SetValue(updateDpAbilityId, (_, _, _, _, _, _) => -1000);
            abilityService.RegisterAbility(updateDpAbilityId, reducedDpCharacterId);

            // Delete a separate character as part of the same operation.
            var character = setup.GetRequiredService<IQueryCharacterService>()
                .GetCharacter(movedCharacterId)!;
            return moveZoneService.DeleteCharacters([character], Reason.Effect);
        });
        abilityService.RegisterAbility(effectAbilityId, effectCharacterId);

        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(new ManualAbilityAction(effectAbilityId));
        setup.MockGameMessageService
            .ChooseAbility(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<AbilityId>>(),
                cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var availableAbilities = callInfo.ArgAt<IEnumerable<AbilityId>>(1).ToArray();
                Assert.Equal(2, availableAbilities.Length);
                Assert.Contains(firstDeletedAbility, availableAbilities);
                Assert.Contains(secondDeletedAbility, availableAbilities);
                return Task.FromResult<AbilityId?>(availableAbilities.First());
            });

        // Act: the activated operation deletes one character; its rules check deletes the other.
        await setup.PuzzleHandler.HandleAsync();

        var triggeredAbilities = setup.GetRequiredService<ITriggeredAbilityStackService>()
            .GetTriggeredAbilitiesToActivate()
            .Abilities
            .Select(ability => ability.AbilityIdentifier)
            .ToArray();
        Assert.Equal(2, triggeredAbilities.Length);
        Assert.Contains(firstDeletedAbility, triggeredAbilities);
        Assert.Contains(secondDeletedAbility, triggeredAbilities);
        Assert.DoesNotContain(reducedDpCharacterId, fieldRepository.GetCharactersInBattleArea(player));
        Assert.DoesNotContain(movedCharacterId, fieldRepository.GetCharactersInBattleArea(player));
        Assert.Equal(2, observedDeletionEvents.Count);
        Assert.All(observedDeletionEvents, eventData => Assert.Equal(TriggerEvent.Deleted, eventData.Event));
        Assert.Contains(observedDeletionEvents, eventData =>
            eventData.AbilityId == firstDeletedAbility
            && eventData.Targets.SequenceEqual([reducedDpCharacterId]));
        Assert.Contains(observedDeletionEvents, eventData =>
            eventData.AbilityId == secondDeletedAbility
            && eventData.Targets.SequenceEqual([movedCharacterId]));

        // This second handler pass asks the player to choose from the common trigger cluster.
        await setup.PuzzleHandler.HandleAsync();
    }

    [Fact]
    public async Task MultipleDeletionsFromOperationShould_PassAllDeletedCharactersToCondition()
    {
        // Requirement: the turn player uses Purge Shine ([Main] All of your opponent's Digimon get -3000 DP for the turn).
        // The opponent has a 3000 DP Digimon (drops to 0 DP and is deleted by the rules) and a 5000 DP Digimon (survives at 2000).
        // The turn player also has a 3000 DP Digimon, which Purge Shine must not touch.
        // Tai: "When an opponent's Digimon is deleted by dropping to 0 DP, you may suspend this Tamer to gain 1 memory."
        // Expected: Tai's controller is asked once, after the deletion, and the deletion carries no reason ability.
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var turnPlayer = new Player(0);
        var opponent = new Player(1);
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();

        var taiCardId = setup.PuzzleHandler.AddCardToLocation(
            turnPlayer,
            CreateCard("TEST-TAI", CardTypes.Tamer, 0),
            Location.BattleArea | Location.TopCard);
        var taiCharacterId = setup.PuzzleHandler.CreateCharacterOnField(turnPlayer, taiCardId, Location.BattleArea);
        var purgeShineCardId = setup.PuzzleHandler.AddCardToLocation(
            turnPlayer,
            CreateCard("TEST-PURGESHINE", CardTypes.Option, -1),
            Location.Hand);
        var (_, ownDigimonId) = CreateDigimon(setup, turnPlayer, "OWN-DIGIMON", 3000);
        var (weakOpponentCardId, weakOpponentId) = CreateDigimon(setup, opponent, "OPPONENT-WEAK", 3000);
        var (_, strongOpponentId) = CreateDigimon(setup, opponent, "OPPONENT-STRONG", 5000);

        // A deleted character can no longer be asked who controlled it, so record the controllers up front.
        var controllers = new[] { ownDigimonId, weakOpponentId, strongOpponentId }
            .ToDictionary(id => id, characterService.GetController);

        // Purge Shine: a procedure that costs 2 and registers a continuous -3000 DP effect on the opponent's Battle Area.
        var purgeShineAbilityId = abilityService.CreateAbility(purgeShineCardId);
        abilityService.SetAbilityType(purgeShineAbilityId, AbilityType.Procedure);
        abilityService.SetLocation(purgeShineAbilityId, Location.Hand);
        abilityService.SetCondition(purgeShineAbilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(purgeShineAbilityId, (_, _, _, _, _, _) => 2);
        abilityService.SetOperation(purgeShineAbilityId, (_, user, _, _, _, _, _) =>
        {
            // Handled by the player, so it is created through the repository: the public CreateAbility(player)
            // needs a currently activating ability, and procedures do not mark themselves as activating.
            var effectId = abilityRepository.CreateAbility(user, purgeShineCardId);
            abilityService.SetAbilityType(effectId, AbilityType.Continuous);
            abilityService.SetAbilityTypeModifier(effectId, AbilityTypeModifier.Field | AbilityTypeModifier.Granted);
            abilityService.SetLocation(effectId, Location.AllZones); // A player handler is only "in location" for AllZones/Unknown.
            abilityService.SetTargetLocation(effectId, Location.Unknown, Location.BattleArea); // Opponent's Battle Area only.
            abilityService.SetEffect(effectId, AppliedEffect.UpdateDp);
            abilityService.SetCondition(effectId, (_, _, _, _, _, _, _, _) => true);
            abilityService.SetValue(effectId, (_, _, _, _, _, _) => -3000);
            abilityService.SetTarget(effectId, (_, _, character, _, _) => character.HasValue);
            abilityService.SetResetInformation(effectId, ResetEvent.TurnEnd);
            abilityService.RegisterAbility(effectId, user);
            return Task.FromResult(1);
        });
        abilityService.RegisterAbility(purgeShineAbilityId, purgeShineCardId);

        // Tai: optional trigger on deletion, only when no ability caused it and one of the deleted Digimon is the opponent's.
        var conditionReasonAbilities = new List<AbilityId?>();
        var taiOperationRuns = 0;
        var taiAbilityId = abilityService.CreateAbility(taiCardId);
        abilityService.SetAbilityType(taiAbilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(taiAbilityId, AbilityTypeModifier.Optional | AbilityTypeModifier.Field);
        abilityService.SetEvent(taiAbilityId, TriggerEvent.Deleted);
        abilityService.SetCondition(taiAbilityId, (_, user, _, characters, _, _, reasonAbility, _) =>
        {
            conditionReasonAbilities.Add(reasonAbility);
            return reasonAbility is null
                   && characters.Any(id => controllers.TryGetValue(id, out var controller) && !controller.Equals(user));
        });
        abilityService.SetOperation(taiAbilityId, (_, _, _, _, _, _, _) =>
        {
            taiOperationRuns++;
            return Task.FromResult(1);
        });
        abilityService.RegisterAbility(taiAbilityId, taiCharacterId);

        gameStateRepository.SetMemory(turnPlayer, 10);
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();

        var purgeShineUsed = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToArray();
                var use = purgeShineUsed
                    ? null
                    : actions.OfType<ProcedureCardAction>().FirstOrDefault(a => a.ProcedureAbilityId == purgeShineAbilityId);
                if (use is null)
                {
                    return actions.OfType<PassTurnAction>().First();
                }

                purgeShineUsed = true;
                return use;
            });
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        var yesNoPlayers = new List<Player>();
        var weakOpponentWasGoneWhenAsked = false;
        setup.MockGameMessageService
            .ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>())
            .Returns(callInfo =>
            {
                yesNoPlayers.Add(callInfo.ArgAt<Player>(0));
                weakOpponentWasGoneWhenAsked = !fieldRepository.GetCharactersInBattleArea(opponent).Contains(weakOpponentId);
                return Task.FromResult(true);
            });

        // Act
        for (var i = 0; i < 10 && taiOperationRuns == 0; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        // Assert
        Assert.True(purgeShineUsed, "Purge Shine should have been used.");
        Assert.DoesNotContain(weakOpponentId, fieldRepository.GetCharactersInBattleArea(opponent));
        Assert.Contains(weakOpponentCardId, fieldRepository.GetCardsInTrash(opponent));
        Assert.Contains(strongOpponentId, fieldRepository.GetCharactersInBattleArea(opponent));
        Assert.Equal(2000, characterService.GetDp(characterService.GetCharacter(strongOpponentId)!));
        Assert.Equal(3000, characterService.GetDp(characterService.GetCharacter(ownDigimonId)!));
        Assert.All(conditionReasonAbilities, reasonAbility => Assert.Null(reasonAbility));
        Assert.Equal([turnPlayer], yesNoPlayers);
        Assert.True(weakOpponentWasGoneWhenAsked, "Tai should trigger after the opponent's Digimon was deleted.");
        Assert.Equal(1, taiOperationRuns);
    }

    [Fact]
    public async Task RapidmonXDeletions_DuringStartOfTurn_JoinTheSameClusterAsTakato()
    {
        // Requirement: When multiple Digimon are deleted by continuous DP reduction during the opponent's
        // Start of Turn, their pending effects must be ordered alongside the already-triggered
        // Start of Your Turn effect.
        // Player 0: two Rapidmon X (10000 DP). Continuous: opponent's Digimon get -4000 DP (-8000 in total).
        //   [All Turns] When an opponent's Digimon is deleted, gain 2 memory.
        // Player 1 (turn player): two suspended 7000 DP Digimon and Takato.
        //   Takato: [Start of Your Turn] If you have 2 or less memory, set it to 3.
        // The opponent's Digimon are immune to effects until the end of player 0's turn (for example from an earlier effect), so the
        // -8000 DP does not apply and they survive player 0's turn. That immunity resets at the end of the turn.
        // Expected: Takato triggers at turn start, the rules check then deletes both Digimon (7000 - 8000), and both
        // Rapidmon triggers join Takato's cluster. The turn player resolves Takato first, then player 0 is offered
        // both Rapidmon abilities, all before the Unsuspend step runs.
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var player0 = new Player(0);
        var player1 = new Player(1);
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        var fieldRepository = setup.GetRequiredService<IGameFieldRepository>();
        var characterService = setup.GetRequiredService<IQueryCharacterService>();
        var characterActionService = setup.GetRequiredService<ICharacterActionService>();
        var triggeredAbilityStack = setup.GetRequiredService<ITriggeredAbilityStackService>();

        var rapidmon = new[]
        {
            CreateDigimon(setup, player0, "BT16-101", 10000),
            CreateDigimon(setup, player0, "BT16-101", 10000),
        };
        var opponentDigimon = new[]
        {
            CreateDigimon(setup, player1, "OPPONENT-1", 7000),
            CreateDigimon(setup, player1, "OPPONENT-2", 7000),
        };
        var takatoCardId = setup.PuzzleHandler.AddCardToLocation(
            player1,
            CreateCard("BT19-080", CardTypes.Tamer, 0),
            Location.BattleArea | Location.TopCard);
        var takatoCharacterId = setup.PuzzleHandler.CreateCharacterOnField(player1, takatoCardId, Location.BattleArea);

        foreach (var (_, characterId) in opponentDigimon)
        {
            Assert.True(characterActionService.Suspend(characterService.GetCharacter(characterId)!));
        }

        // A deleted character can no longer be asked who controlled it, so record the controllers up front.
        var controllers = opponentDigimon.Concat(rapidmon)
            .ToDictionary(c => c.CharacterId, c => characterService.GetController(c.CharacterId));

        var rapidmonAbilityIds = new List<AbilityId>();
        var rapidmonOperationRuns = 0;
        foreach (var (cardId, characterId) in rapidmon)
        {
            // Continuous: the opponent's Digimon get -4000 DP.
            var dpReductionId = abilityService.CreateAbility(cardId);
            abilityService.SetAbilityType(dpReductionId, AbilityType.Continuous);
            abilityService.SetAbilityTypeModifier(dpReductionId, AbilityTypeModifier.Field);
            abilityService.SetLocation(dpReductionId, Location.BattleArea);
            abilityService.SetTargetLocation(dpReductionId, Location.Unknown, Location.BattleArea);
            abilityService.SetEffect(dpReductionId, AppliedEffect.UpdateDp);
            abilityService.SetCondition(dpReductionId, (_, _, _, _, _, _, _, _) => true);
            abilityService.SetValue(dpReductionId, (_, _, _, _, _, _) => -4000);
            abilityService.SetTarget(dpReductionId, (_, _, character, _, _) => character.HasValue);
            abilityService.RegisterAbility(dpReductionId, characterId);

            // [All Turns] When an opponent's Digimon is deleted, gain 2 memory.
            var abilityId = abilityService.CreateAbility(cardId);
            abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
            abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field);
            abilityService.SetEvent(abilityId, TriggerEvent.Deleted);
            abilityService.SetCondition(abilityId, (_, user, _, characters, _, _, _, _) =>
                characters.Any(id => controllers.TryGetValue(id, out var controller) && !controller.Equals(user)));
            abilityService.SetOperation(abilityId, (_, user, _, _, _, _, _) =>
            {
                rapidmonOperationRuns++;
                gameStateRepository.AddMemory(user, 2);
                return Task.FromResult(1);
            });
            abilityService.RegisterAbility(abilityId, characterId);
            rapidmonAbilityIds.Add(abilityId);
        }

        // Takato: [Start of Your Turn] If you have 2 or less memory, set it to 3.
        var takatoOperationRuns = 0;
        var takatoAbilityId = abilityService.CreateAbility(takatoCardId);
        abilityService.SetAbilityType(takatoAbilityId, AbilityType.Triggered);
        abilityService.SetAbilityTypeModifier(takatoAbilityId, AbilityTypeModifier.Field | AbilityTypeModifier.Character);
        abilityService.SetEvent(takatoAbilityId, TriggerEvent.TurnStart);
        abilityService.SetCondition(takatoAbilityId, (_, user, _, _, _, _, _, reasonPlayer) =>
            Equals(reasonPlayer, user) && gameStateRepository.GetMemory(user) <= 2);
        abilityService.SetOperation(takatoAbilityId, (_, user, _, _, _, _, _) =>
        {
            takatoOperationRuns++;
            gameStateRepository.SetMemory(user, 3);
            return Task.FromResult(1);
        });
        abilityService.RegisterAbility(takatoAbilityId, takatoCardId);

        // Immunity: player 1's characters are immune to effects (the DP reduction among them) until the turn ends.
        // Like Purge Shine, this is a granted effect of a player, created through the repository.
        var immunityId = setup.GetRequiredService<IAbilityRepository>().CreateAbility(player1, takatoCardId);
        abilityService.SetAbilityType(immunityId, AbilityType.Continuous);
        abilityService.SetAbilityTypeModifier(immunityId, AbilityTypeModifier.Field | AbilityTypeModifier.Granted);
        abilityService.SetLocation(immunityId, Location.AllZones); // A player handler is only "in location" for AllZones/Unknown.
        abilityService.SetTargetLocation(immunityId, Location.BattleArea, Location.Unknown); // Player 1's Battle Area only.
        abilityService.SetEffect(immunityId, AppliedEffect.ImmuneToEffect);
        abilityService.SetCondition(immunityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(immunityId, (_, _, _, _, _, _) => 1); // A value of 1 negates the effect.
        abilityService.SetTarget(immunityId, (_, _, character, _, _) => character.HasValue);
        abilityService.SetResetInformation(immunityId, ResetEvent.TurnEnd);
        abilityService.RegisterAbility(immunityId, player1);

        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Player 0's turn is in its Main phase and their memory has dropped to -1 (player 1 therefore has 1), so the turn ends on its own.
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        gameStateRepository.SetMemory(player0, -1);

        // Act 1: the handler enters the turn end step of player 0's turn.
        await setup.PuzzleHandler.HandleAsync();
        Assert.True(gameStateRepository.IsTurnEnding);
        Assert.Equal(player0, gameStateRepository.GetTurnPlayer());
        Assert.All(opponentDigimon, d => Assert.Contains(d.CharacterId, fieldRepository.GetCharactersInBattleArea(player1)));

        // Act 2: nothing is pending, so player 1's turn begins and the immunity resets (Unsuspend phase, step 0): Takato triggers,
        // then the rules check deletes both Digimon. Stop as soon as the new turn has started, so nothing of it is resolved yet.
        while (gameStateRepository.IsTurnEnding)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.Equal(player1, gameStateRepository.GetTurnPlayer());
        Assert.Equal(TurnPhase.Unsuspend, gameStateRepository.GetTurnPhase());

        // Assert 1: both Digimon were deleted before anything was resolved or unsuspended, and the turn player must
        // choose from the shared cluster, which holds Takato only (the opponent's triggers wait their turn).
        Assert.DoesNotContain(opponentDigimon[0].CharacterId, fieldRepository.GetCharactersInBattleArea(player1));
        Assert.DoesNotContain(opponentDigimon[1].CharacterId, fieldRepository.GetCharactersInBattleArea(player1));
        Assert.Equal(0, takatoOperationRuns);
        var (firstPlayer, firstAbilities) = triggeredAbilityStack.GetTriggeredAbilitiesToActivate();
        Assert.Equal(player1, firstPlayer);
        Assert.Equal([takatoAbilityId], firstAbilities.Select(a => a.AbilityIdentifier));

        // Act 3: the turn player resolves Takato.
        await setup.PuzzleHandler.HandleAsync();

        // Assert 2: Rapidmon's two triggers are the next pending abilities, offered to player 0, in the same cluster.
        Assert.Equal(1, takatoOperationRuns);
        Assert.Equal(0, rapidmonOperationRuns);
        Assert.Equal(1, gameStateRepository.GetTurnPhaseStep()); // The Unsuspend step has not run yet.
        var (secondPlayer, secondAbilities) = triggeredAbilityStack.GetTriggeredAbilitiesToActivate();
        Assert.Equal(player0, secondPlayer);
        Assert.Equivalent(rapidmonAbilityIds, secondAbilities.Select(a => a.AbilityIdentifier).ToArray());
    }

    private static RulesProcessingScenario CreateScenario(Card card, Location area = Location.BattleArea)
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        var cardId = setup.PuzzleHandler.AddCardToLocation(
            player,
            card,
            area | Location.TopCard);
        var characterId = setup.PuzzleHandler.CreateCharacterOnField(player, cardId, area);

        setup.GetRequiredService<IGameStateRepository>().AdvanceToPhase(TurnPhase.Main);
        setup.GetRequiredService<IGameStateRepository>().IncrementPhaseStep();
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(new PassTurnAction());

        return new RulesProcessingScenario(setup, cardId, characterId);
    }

    private static async Task ProcessRules(RulesProcessingScenario scenario)
    {
        await scenario.Setup.PuzzleHandler.HandleAsync();
    }

    private static Card CreateCard(string setId, CardTypes cardType, int dp)
    {
        return new Card
        {
            SetId = setId,
            CardType = cardType,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            DP = dp,
        };
    }

    private static AbilityId RegisterContinuousEffect(
        RulesProcessingScenario scenario,
        AppliedEffect effect,
        int value)
    {
        var abilityService = scenario.Setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(scenario.CardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetEffect(abilityId, effect);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => value);
        abilityService.RegisterAbility(abilityId, scenario.CharacterId);
        return abilityId;
    }

    private static void RegisterDeletedAbility(RulesProcessingScenario scenario, Action operation)
    {
        var abilityService = scenario.Setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(scenario.CardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, TriggerEvent.Deleted);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            operation();
            return Task.FromResult(0);
        });
        abilityService.RegisterAbility(abilityId, scenario.CharacterId);
        scenario.DeletedAbilityId = abilityId;
    }

    private static AbilityId RegisterDeletionEventObserver(
        IAbilityService abilityService,
        (GameCardId CardId, GameCharacterId CharacterId) character,
        ICollection<(AbilityId AbilityId, TriggerEvent? Event, GameCharacterId[] Targets)> observedEvents)
    {
        var abilityId = abilityService.CreateAbility(character.CardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityService.SetEvent(abilityId, TriggerEvent.Deleted);
        abilityService.SetCondition(abilityId, (id, _, _, targets, _, triggerEvent, _, _) =>
        {
            if (triggerEvent is TriggerEvent.Deleted && targets.Contains(character.CharacterId))
            {
                observedEvents.Add((id, triggerEvent, targets.ToArray()));
            }

            return true;
        });
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) => Task.FromResult(0));
        abilityService.RegisterAbility(abilityId, character.CharacterId);
        return abilityId;
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) CreateDigimon(
        PuzzleHandlerMockCreation setup,
        Player player,
        string setId,
        int dp)
    {
        var cardId = setup.PuzzleHandler.AddCardToLocation(
            player,
            CreateCard(setId, CardTypes.Digimon, dp),
            Location.BattleArea | Location.TopCard);
        var characterId = setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
        return (cardId, characterId);
    }

    private static void AssertDeletionTriggerQueued(RulesProcessingScenario scenario)
    {
        var (_, abilities) = scenario.Setup.GetRequiredService<ITriggeredAbilityStackService>()
            .GetTriggeredAbilitiesToActivate();
        Assert.Contains(scenario.DeletedAbilityId!.Value,
            abilities.Select(ability => ability.AbilityIdentifier));
    }

    private static void AssertNoDeletionTrigger(RulesProcessingScenario scenario)
    {
        var (_, abilities) = scenario.Setup.GetRequiredService<ITriggeredAbilityStackService>()
            .GetTriggeredAbilitiesToActivate();
        Assert.DoesNotContain(scenario.DeletedAbilityId!.Value,
            abilities.Select(ability => ability.AbilityIdentifier));
    }

    private sealed class RulesProcessingScenario(
        PuzzleHandlerMockCreation setup,
        GameCardId cardId,
        GameCharacterId characterId)
    {
        public GameCardId CardId { get; } = cardId;

        public GameCharacterId CharacterId { get; } = characterId;

        public AbilityId? DeletedAbilityId { get; set; }

        public PuzzleHandlerMockCreation Setup { get; } = setup;
    }
}
