namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameStateService;
using AbilityStateServices.TriggeredAbilityStack;
using Abstractions.Types;
using Data;
using Data.Types;
using Mocking;
using NSubstitute;
using Rules.Repositories.AbilityRepository;
using Rules.Repositories.GameCharacterRepository;
using Rules.Repositories.GameFieldRepository;

public class CharacterToHandShould
{
    [Fact]
    public async Task MoveTheTopCardToHandAndTrashTheRestOfTheStack()
    {
        var scenario = NewScenario();
        var digivolution = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);
        var link = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(3), scenario.CharacterId, Location.LinkedCard);

        var returned = await Return(scenario);

        var field = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.Equal(1, returned);
        Assert.Contains(scenario.CardId, field.GetCardsInHand(new Player(0)));
        Assert.Contains(digivolution, field.GetCardsInTrash(new Player(0)));
        Assert.Contains(link, field.GetCardsInTrash(new Player(0)));
        Assert.True(field.GetCharacterLocation(scenario.CharacterId).HasFlag(Location.Removed));
    }

    [Theory]
    [InlineData(TriggerEvent.ToHand, true)]
    [InlineData(TriggerEvent.Deleted, false)]
    public async Task RaiseToHandWithTheReturnedCharacterAndNotDeleted(TriggerEvent listenedFor, bool expected)
    {
        var scenario = NewScenario();
        var heard = false;
        var abilities = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilities.CreateAbility(scenario.CardId);
        abilities.SetAbilityType(abilityId, AbilityType.Triggered);
        abilities.SetEvent(abilityId, listenedFor);
        abilities.SetCondition(abilityId, (_, _, _, characters, _, _, _, _) =>
        {
            heard |= characters.Contains(scenario.CharacterId);
            return true;
        });
        abilities.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => Task.FromResult(0));
        abilities.RegisterAbility(abilityId, scenario.CharacterId);

        await Return(scenario);

        Assert.Equal(expected, heard);
    }

    [Theory]
    [InlineData(AppliedEffect.CannotToHand)]
    [InlineData(AppliedEffect.CannotLeaveField)]
    public async Task LeaveTheCharacterOnTheFieldWhenPrevented(AppliedEffect prevention)
    {
        var scenario = NewScenario();
        var abilities = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilities.CreateAbility(scenario.CardId);
        abilities.SetAbilityType(abilityId, AbilityType.Continuous);
        abilities.SetLocation(abilityId, Location.BattleArea);
        abilities.SetEffect(abilityId, prevention);
        abilities.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilities.SetValue(abilityId, (_, _, _, _, _, _) => 1);
        abilities.RegisterAbility(abilityId, scenario.CharacterId);

        var returned = await Return(scenario);

        Assert.Equal(0, returned);
        Assert.NotNull(scenario.Setup.GetRequiredService<IGameCharacterRepository>().Get(scenario.CharacterId));
        Assert.DoesNotContain(scenario.CardId, scenario.Setup.GetRequiredService<IGameFieldRepository>().GetCardsInHand(new Player(0)));
    }

    [Theory]
    [InlineData(Location.DigivolutionCard)]
    [InlineData(Location.LinkedCard)]
    public async Task TrashACardUnderTheTopCardByRuleWhenReturnedByEffect(Location under)
    {
        // Requirement: the top card goes to hand by effect, but the cards trashed from under it are trashed by rule.
        var scenario = NewScenario();
        var cardUnder = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, under);
        var toHand = Listen(scenario.Setup, scenario.CardId, scenario.CharacterId, TriggerEvent.ToHand, Location.AllZones);
        var trashed = Listen(scenario.Setup, cardUnder, cardUnder, TriggerEvent.Trashed, Location.Trash);

        await Return(scenario);

        Assert.Equal(Reason.Effect, Assert.Single(toHand).Reason);
        var trashEvent = Assert.Single(trashed);
        Assert.Equal(Reason.Rule, trashEvent.Reason);
        Assert.Null(trashEvent.ReasonAbility);
        Assert.Null(trashEvent.ReasonPlayer);
    }

    [Theory]
    [InlineData(Location.DigivolutionCard)]
    [InlineData(Location.LinkedCard)]
    public async Task TrashACardUnderTheTopCardByRuleWhenDeletedByEffect(Location under)
    {
        // Requirement: the same applies to deletion. The character is deleted by effect, and the cards under it are trashed by rule.
        var scenario = NewScenario();
        var cardUnder = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, under);
        var deleted = Listen(scenario.Setup, scenario.CardId, scenario.CharacterId, TriggerEvent.Deleted, Location.AllZones);
        var trashed = Listen(scenario.Setup, cardUnder, cardUnder, TriggerEvent.Trashed, Location.Trash);

        await scenario.Setup.GetRequiredService<IGameStateService>().DeleteCharacters([scenario.CharacterId], Reason.Effect);

        Assert.Equal(Reason.Effect | Reason.Deleted, Assert.Single(deleted).Reason);
        var trashEvent = Assert.Single(trashed);
        Assert.Equivalent(new[] { scenario.CardId, cardUnder }, trashEvent.Cards);
        Assert.Equal(Reason.Rule, trashEvent.Reason);
        Assert.Null(trashEvent.ReasonAbility);
        Assert.Null(trashEvent.ReasonPlayer);
    }

    [Fact]
    public async Task ReportEveryTrashedCardAndNotTheTopCard()
    {
        var scenario = NewScenario();
        var digivolution = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);
        var link = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(3), scenario.CharacterId, Location.LinkedCard);
        var trashed = Listen(scenario.Setup, digivolution, digivolution, TriggerEvent.Trashed, Location.Trash);

        await Return(scenario);

        Assert.Equivalent(new[] { digivolution, link }, Assert.Single(trashed).Cards);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task KeepTheTrashedCardsOnTheRemovedCharacter(bool delete)
    {
        // Requirement: the character is marked as removed first, so trashing the cards under it does not take them out of its state.
        var scenario = NewScenario();
        var digivolution = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);
        var link = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(3), scenario.CharacterId, Location.LinkedCard);
        var service = scenario.Setup.GetRequiredService<IGameStateService>();

        await (delete
            ? service.DeleteCharacters([scenario.CharacterId], Reason.Effect)
            : service.CharactersToHand([scenario.CharacterId], Reason.Effect));

        var character = scenario.Setup.GetRequiredService<IGameCharacterRepository>().Get(scenario.CharacterId);
        Assert.NotNull(character);
        Assert.Equal(scenario.CardId, character.TopCard);
        Assert.Equal([digivolution], character.DigivolutionCards);
        Assert.Equal([link], character.LinkedCards);
        var trash = scenario.Setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(new Player(0)).ToList();
        Assert.Contains(digivolution, trash);
        Assert.Contains(link, trash);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RaiseOneTrashedEventAfterEveryCharacterHasLeft(bool delete)
    {
        // Requirement: characters leaving together have their cards trashed at the same time, so there is one event.
        var scenario = NewScenario();
        var puzzle = scenario.Setup.PuzzleHandler;
        var (otherId, otherCardId) = puzzle.AddCharacterOnField(new Player(0), Digimon(2), Location.BattleArea);
        var first = puzzle.AddCardToCharacter(Digimon(3), scenario.CharacterId, Location.DigivolutionCard);
        var second = puzzle.AddCardToCharacter(Digimon(4), otherId, Location.DigivolutionCard);
        var field = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        var heard = new List<(IReadOnlyList<GameCardId> Cards, bool AllHadLeft)>();
        var abilities = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilities.CreateAbility(first);
        abilities.SetAbilityType(abilityId, AbilityType.Triggered);
        abilities.SetEvent(abilityId, TriggerEvent.Trashed);
        abilities.SetLocation(abilityId, Location.Trash);
        abilities.SetCondition(abilityId, (_, _, cards, _, _, _, _, _) =>
        {
            var allHadLeft = new[] { scenario.CharacterId, otherId }.All(id => field.GetCharacterLocation(id).HasFlag(Location.Removed));
            heard.Add((cards.ToList(), allHadLeft));
            return true;
        });
        abilities.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => Task.FromResult(0));
        abilities.RegisterAbility(abilityId, first);

        var service = scenario.Setup.GetRequiredService<IGameStateService>();
        GameCharacterId[] both = [scenario.CharacterId, otherId];
        await (delete ? service.DeleteCharacters(both, Reason.Effect) : service.CharactersToHand(both, Reason.Effect));

        var trashEvent = Assert.Single(heard);
        // Deletion also sends the top cards to the trash.
        GameCardId[] expected = delete ? [scenario.CardId, otherCardId, first, second] : [first, second];
        Assert.Equivalent(expected, trashEvent.Cards);
        Assert.True(trashEvent.AllHadLeft);
    }

    [Fact]
    public async Task RaiseOneTrashedEventWhenTheRulesCheckTrashesSeveralCharacters()
    {
        // A Digimon without DP is not a valid character, so the rules check trashes it.
        var scenario = NewScenario();
        var puzzle = scenario.Setup.PuzzleHandler;
        var (firstInvalid, firstTop) = puzzle.AddCharacterOnField(new Player(0), Digimon(2, dp: -1), Location.BattleArea);
        var (secondInvalid, secondTop) = puzzle.AddCharacterOnField(new Player(0), Digimon(3, dp: -1), Location.BattleArea);
        var first = puzzle.AddCardToCharacter(Digimon(4), firstInvalid, Location.DigivolutionCard);
        var second = puzzle.AddCardToCharacter(Digimon(5), secondInvalid, Location.DigivolutionCard);
        var trashed = Listen(scenario.Setup, first, first, TriggerEvent.Trashed, Location.Trash);
        scenario.Setup.CaptureOpenGameStateActionsOnce(_ => { });
        scenario.Setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));

        await puzzle.HandleAsync();

        var trashEvent = Assert.Single(trashed);
        Assert.Equal(Reason.Rule, trashEvent.Reason);
        Assert.Equivalent(new[] { firstTop, secondTop, first, second }, trashEvent.Cards);
    }

    [Fact]
    public async Task ActivateATrashedByRuleAbilityThroughThePuzzleHandler()
    {
        var scenario = NewScenario();
        var cardUnder = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);
        var activations = 0;
        var abilities = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilities.CreateAbility(cardUnder);
        abilities.SetAbilityType(abilityId, AbilityType.Triggered);
        abilities.SetEvent(abilityId, TriggerEvent.Trashed);
        abilities.SetLocation(abilityId, Location.Trash);
        abilities.SetCondition(abilityId, (_, _, _, _, _, _, reason, _) => reason == Reason.Rule);
        abilities.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => Task.FromResult(++activations));
        abilities.RegisterAbility(abilityId, cardUnder);

        scenario.Setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));

        await Return(scenario);
        scenario.Setup.GetRequiredService<ITriggeredAbilityStackService>().AddTriggerClusterToAbilityStack();
        await scenario.Setup.PuzzleHandler.HandleAsync();

        Assert.Equal(1, activations);
    }

    [Fact]
    public async Task NotTrashAnythingWhenTheReturnIsPrevented()
    {
        var scenario = NewScenario();
        var cardUnder = scenario.Setup.PuzzleHandler.AddCardToCharacter(Digimon(2), scenario.CharacterId, Location.DigivolutionCard);
        var trashed = Listen(scenario.Setup, cardUnder, cardUnder, TriggerEvent.Trashed, Location.AllZones);
        var abilities = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilities.CreateAbility(scenario.CardId);
        abilities.SetAbilityType(abilityId, AbilityType.Continuous);
        abilities.SetLocation(abilityId, Location.BattleArea);
        abilities.SetEffect(abilityId, AppliedEffect.CannotToHand);
        abilities.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilities.SetValue(abilityId, (_, _, _, _, _, _) => 1);
        abilities.RegisterAbility(abilityId, scenario.CharacterId);

        await Return(scenario);

        Assert.Empty(trashed);
        Assert.DoesNotContain(cardUnder, scenario.Setup.GetRequiredService<IGameFieldRepository>().GetCardsInTrash(new Player(0)));
    }

    /// <summary>
    /// Registers a triggered ability that records each distinct event it is offered.
    /// </summary>
    private static List<HeardEvent> Listen(
        PuzzleHandlerMockCreation setup,
        GameCardId source,
        AbilityHandler handler,
        TriggerEvent triggerEvent,
        Location location)
    {
        var heard = new List<HeardEvent>();
        var abilities = setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilities.CreateAbility(source);
        abilities.SetAbilityType(abilityId, AbilityType.Triggered);
        abilities.SetEvent(abilityId, triggerEvent);
        abilities.SetLocation(abilityId, location);
        abilities.SetCondition(abilityId, (_, _, cards, _, _, reasonAbility, reason, reasonPlayer) =>
        {
            heard.Add(new HeardEvent(cards.ToList(), reason, reasonAbility, reasonPlayer));
            return true;
        });
        abilities.SetOperation(abilityId, (_, _, _, _, _, _, _, _) => Task.FromResult(0));
        abilities.RegisterAbility(abilityId, handler);
        return heard;
    }

    private sealed record HeardEvent(IReadOnlyList<GameCardId> Cards, Reason Reason, AbilityId? ReasonAbility, Player? ReasonPlayer);

    private static Task<int> Return((PuzzleHandlerMockCreation Setup, GameCharacterId CharacterId, GameCardId CardId) scenario) =>
        scenario.Setup.GetRequiredService<IGameStateService>().CharactersToHand([scenario.CharacterId], Reason.Effect);

    private static (PuzzleHandlerMockCreation Setup, GameCharacterId CharacterId, GameCardId CardId) NewScenario()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var (characterId, cardId) = setup.PuzzleHandler.AddCharacterOnField(new Player(0), Digimon(1), Location.BattleArea);
        return (setup, characterId, cardId);
    }

    private static Card Digimon(int name, int dp = 1000) => new()
    {
        SetId = $"SET-{name}", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = name, PlayCost = 1, Dp = dp,
    };
}
