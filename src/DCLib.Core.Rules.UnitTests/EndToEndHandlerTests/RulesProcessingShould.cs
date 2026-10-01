namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DCLib.Core.Rules.Services.Ability;
using DCLib.Core.Rules.StateServices;
using NSubstitute;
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
        var characterService = scenario.Setup.GetRequiredService<CharacterQueryService>();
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
        var characterService = scenario.Setup.GetRequiredService<CharacterQueryService>();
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
        abilityService.SetValue(abilityId, (_, _, _, _, _) => value);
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
            return 0;
        });
        abilityService.RegisterAbility(abilityId, scenario.CharacterId);
        scenario.DeletedAbilityId = abilityId;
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
