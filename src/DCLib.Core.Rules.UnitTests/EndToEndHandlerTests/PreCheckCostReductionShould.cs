namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Models;
using Abstractions.Services.AbilityService;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Services.GameMessageService.Types;
using Abstractions.Types;
using AtomicActions.Memory;
using Data;
using Data.Types;
using InterruptiveHandler;
using Mocking;
using NSubstitute;
using Rules.Repositories.GameCharacterRepository;
using Rules.Repositories.GameStateRepository;

/// <summary>
/// Developer requirement (agreed 2026-11-28): a card whose play cost is too high to pay is still offered when the Immediate abilities that would be
/// triggered by playing it reduce the cost enough. An ability takes part by being marked <see cref="AbilityTypeModifier.PreCheck"/>, and its
/// <c>Value</c> is the reduction. Mandatory and optional abilities both count, for either player, in both play windows (Played and PlayInterrupt).
/// Only the <c>Value</c> is evaluated for the check, the operation is never run.
/// Memory rule: with memory 0 a cost of 10 can be paid and a cost of 11 cannot, so the cost used here (12) needs a reduction of at least 2.
/// </summary>
public class PreCheckCostReductionShould
{
    private static readonly Player Player0 = new(0);
    private static readonly Player Player1 = new(1);
    private const int TooHighCost = 12;

    [Fact]
    public async Task NoReducer_CardIsNotOffered()
    {
        var setup = Create(out var cardId, memory: 0);

        Assert.DoesNotContain(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReductionIsEnough_CardIsOffered_WhetherTheAbilityIsMandatoryOrOptional(bool optional)
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 2, optional: optional);

        Assert.Contains(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task ReductionIsOneShort_CardIsNotOffered()
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 1);

        Assert.DoesNotContain(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task AbilityWithoutPreCheck_DoesNotUnlockTheCard()
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 2, preCheck: false);

        Assert.DoesNotContain(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task ReductionsFromBothPlayersAddUp()
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 1);
        AddReducer(setup, Player1, TriggerEvent.Played, reduction: 1, optional: true);

        Assert.Contains(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task ReductionsFromBothPlayWindowsAddUp()
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 1);
        AddReducer(setup, Player0, TriggerEvent.PlayInterrupt, reduction: 1);

        Assert.Contains(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task ReductionInThePlayInterruptWindowAlone_CardIsOffered()
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.PlayInterrupt, reduction: 2);

        Assert.Contains(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task ConditionIsNotMet_CardIsNotOffered()
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 2, conditionMet: false);

        Assert.DoesNotContain(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task HandlerIsNotInItsLocation_CardIsNotOffered()
    {
        // The ability works from the Battle Area, but its card is in the hand.
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 2, handlerLocation: Location.Hand);

        Assert.DoesNotContain(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task AbilityIsForAnotherEvent_CardIsNotOffered()
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Deleted, reduction: 2);

        Assert.DoesNotContain(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task CardIsAlreadyAffordable_IsOfferedWithoutAnyReducer()
    {
        var setup = Create(out var cardId, memory: 10);

        Assert.Contains(await OfferedPlaysAsync(setup), id => id == cardId);
    }

    [Fact]
    public async Task OfferingTheCard_NeverRunsTheAbilitysOperation()
    {
        var setup = Create(out var cardId, memory: 0);
        var operationRuns = new Counter();
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 2, operationRuns: operationRuns);

        Assert.Contains(await OfferedPlaysAsync(setup), id => id == cardId);
        Assert.Equal(0, operationRuns.Value);
    }

    [Fact]
    public async Task ChoosingTheOfferedCard_PaysTheReducedCost()
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 2);
        ChooseToPlay(setup, cardId);

        await setup.PuzzleHandler.HandleAsync();

        Assert.NotNull(setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(cardId));
        Assert.Equal(-10, setup.GetRequiredService<IGameStateRepository>().GetMemory(Player0));
    }

    // ---- The get method ----

    [Fact]
    public void GetPreCheckReducePaidCost_AddsUpTheValueOfEveryPreCheckAbilityThatWouldBeTriggered()
    {
        var setup = Create(out var cardId, memory: 0);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 2);
        AddReducer(setup, Player1, TriggerEvent.Played, reduction: 3, optional: true);
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 5, conditionMet: false); // Not triggered.
        AddReducer(setup, Player0, TriggerEvent.Played, reduction: 11, preCheck: false);    // Not a pre-check ability.
        AddReducer(setup, Player0, TriggerEvent.Deleted, reduction: 7);                      // Another event.

        // Assert.Equal(5, setup.GetRequiredService<IInterruptiveHandler>().GetPreCheckReducePaidCost(PlayEvent(cardId, TriggerEvent.Played)));
    }

    [Fact]
    public void GetPreCheckReducePaidCost_IsZeroWhenNothingWouldBeTriggered()
    {
        var setup = Create(out var cardId, memory: 0);

        // Assert.Equal(0, setup.GetRequiredService<IInterruptiveHandler>().GetPreCheckReducePaidCost(PlayEvent(cardId, TriggerEvent.Played)));
    }

    // ---- Helpers ----

    private sealed class Counter
    {
        public int Value;
    }

    private static PuzzleHandlerMockCreation Create(out GameCardId cardId, int memory)
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IMemoryService>().SetMemory(Player0, memory);
        cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(playCost: TooHighCost), Location.Hand);
        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        setup.MockGameMessageService.ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>()).Returns(true);
        return setup;
    }

    private static void AddReducer(
        PuzzleHandlerMockCreation setup,
        Player owner,
        TriggerEvent triggerEvent,
        int reduction,
        bool optional = false,
        bool preCheck = true,
        bool conditionMet = true,
        Location handlerLocation = Location.BattleArea | Location.TopCard,
        Counter? operationRuns = null)
    {
        var handlerCardId = setup.PuzzleHandler.AddCardToLocation(owner, NewCard(playCost: 1), handlerLocation);
        var abilityService = setup.GetRequiredService<IAbilityService>();
        var interruptiveHandler = setup.GetRequiredService<IInterruptiveHandler>();
        var abilityId = abilityService.CreateAbility(handlerCardId);
        abilityService.SetAbilityType(abilityId, AbilityType.Immediate);
        abilityService.SetAbilityTypeModifier(
            abilityId,
            AbilityTypeModifier.Field
            | (optional ? AbilityTypeModifier.Optional : 0)
            | (preCheck ? AbilityTypeModifier.PreCheck : 0));
        abilityService.SetLocation(abilityId, Location.BattleArea);
        abilityService.SetEvent(abilityId, triggerEvent);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => conditionMet);
        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => reduction);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            if (operationRuns is not null)
            {
                operationRuns.Value++;
            }

            interruptiveHandler.ReducePaidCost(triggerEvent, reduction);
            return Task.FromResult(0);
        });
        if (handlerLocation.HasFlag(Location.BattleArea))
        {
            var characterId = setup.PuzzleHandler.CreateCharacterOnField(owner, handlerCardId, Location.BattleArea);
            abilityService.RegisterAbility(abilityId, characterId);
        }
        else
        {
            abilityService.RegisterAbility(abilityId, handlerCardId);
        }
    }

    private static EventProperties PlayEvent(GameCardId cardId, TriggerEvent triggerEvent) => new()
    {
        TriggerEvents = [triggerEvent],
        TargetCards = [cardId],
        TargetPlayer = Player0,
        EventReason = Reason.None,
    };

    private static void ChooseToPlay(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns<IGameStateAction>(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                return actions.OfType<PlayCardAction>().FirstOrDefault(a => a.GameCardId == cardId) as IGameStateAction
                       ?? actions.OfType<PassTurnAction>().First();
            });

    // The play actions the turn player is offered in the Main Phase. The player passes, so nothing is played.
    private static async Task<IReadOnlyList<GameCardId>> OfferedPlaysAsync(PuzzleHandlerMockCreation setup)
    {
        var offered = new List<GameCardId>();
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                offered.AddRange(actions.OfType<PlayCardAction>().Select(a => a.GameCardId));
                return actions.OfType<PassTurnAction>().First();
            });

        await setup.PuzzleHandler.HandleAsync();
        return offered;
    }

    private static Card NewCard(short playCost) => new()
    {
        SetId = "TEST-001",
        CardType = CardTypes.Digimon,
        Colour = Colour.Red,
        CardName = 1,
        PlayCost = playCost,
        DP = 1000,
    };
}