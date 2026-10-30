namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Models;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.InterruptiveHandler;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using Mocking;
using NSubstitute;
using Xunit;

/// <summary>
/// Coverage for cancelling and cost reduction on <c>InterruptiveHandler</c>:
/// <c>CancelInterruptingEvent</c>, <c>CancelInterruptingEventForTarget</c> and <c>ReducePaidCost</c>.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-10-29 and 2026-10-30):
/// <list type="bullet">
/// <item><description>An interrupt can cancel the whole event, or only one target of it (a card or a character).
/// Cancelling does not stop the other interrupts triggered by the same event.</description></item>
/// <item><description>You cannot cancel what is already cancelled: a second cancel returns <c>false</c>. That includes a
/// per-target cancel after the whole event was cancelled.</description></item>
/// <item><description>Cancelling the whole event marks every target of the event as cancelled in the returned information.</description></item>
/// <item><description>All accessors only act on the window of the event they name, and return <c>false</c> otherwise
/// (including outside any window).</description></item>
/// </list>
/// The per-target methods must be on <c>IInterruptiveHandler</c> for these tests to compile.
/// These tests resolve <c>IInterruptiveHandler</c> from DI and drive it directly, so they do not wait for the Action services to be wired in.
/// Operation delegates are synchronous today, so nested windows are blocked on with <c>GetResult()</c>.
/// That is safe here because no player choice is awaited (the mock answers synchronously).
/// </remarks>
public class InterruptiveHandlerAccessorsShould
{
    // ---- Whole-event cancel ----

    [Fact]
    public async Task CancelTheWholeEventAndMarkEveryTargetCancelledWhenAnInterruptCancelsTheEvent()
    {
        // Scenario (per developer): an interrupt on Deleted cancels the whole deletion, which targets two Digimon.
        // Expected: the call succeeds, the window reports the cancellation, and both targets are marked cancelled.
        var scenario = Arrange();
        var cancelResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => cancelResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted)));

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { true }, cancelResults);
        Assert.True(result.CancelAction);
        Assert.Equivalent(new[] { scenario.CharacterA, scenario.CharacterB }, result.CancelledOnCharacters);
        Assert.Equivalent(new[] { scenario.CardA, scenario.CardB }, result.CancelledOnCards);
    }

    [Fact]
    public async Task ReturnFalseWhenCancellingTheWholeEventAgain()
    {
        // Scenario (per developer): two interrupts on Deleted both try to cancel the whole deletion.
        // Expected: the first succeeds, the second returns false (it cannot cancel what is already cancelled),
        // and both interrupts still run, because cancelling does not stop the other interrupts.
        var scenario = Arrange();
        var cancelResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => cancelResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted)));
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => cancelResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted)));

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { true, false }, cancelResults);
        Assert.True(result.CancelAction);
    }

    [Fact]
    public async Task NotCancelTheOuterWindowWhenANestedWindowIsCancelled()
    {
        // Scenario (per developer): an interrupt on Deleted opens a nested Played window, and an interrupt
        // there cancels Played.
        // Expected: the nested window reports the cancellation, and the outer Deleted window does not.
        var scenario = Arrange();
        var nestedCancelFlags = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted, () =>
            nestedCancelFlags.Add(scenario.Handler
                .TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Played), CancellationToken.None)
                .GetAwaiter().GetResult()
                .CancelAction));
        RegisterInterrupt(scenario, TriggerEvent.Played,
            () => scenario.Handler.CancelInterruptingEvent(TriggerEvent.Played));

        var outerResult = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { true }, nestedCancelFlags);
        Assert.False(outerResult.CancelAction);
        Assert.Empty(outerResult.CancelledOnCharacters);
    }

    // ---- Per-target cancel ----

    [Fact]
    public async Task CancelOnlyTheNamedCharacterWhenAnInterruptCancelsOneTarget()
    {
        // Scenario (per developer): the deletion targets Digimon A and B, and an interrupt cancels it for A only.
        // Expected: the call succeeds, only A is marked cancelled, and the whole event is not cancelled.
        var scenario = Arrange();
        var cancelResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => cancelResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CharacterA)));

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { true }, cancelResults);
        Assert.False(result.CancelAction);
        Assert.Equivalent(new[] { scenario.CharacterA }, result.CancelledOnCharacters);
        Assert.Empty(result.CancelledOnCards);
    }

    [Fact]
    public async Task CancelOnlyTheNamedCardWhenAnInterruptCancelsOneTarget()
    {
        // Scenario (per developer): the event targets cards A and B, and an interrupt cancels it for card A only.
        // Expected: the call succeeds, only card A is marked cancelled, and the whole event is not cancelled.
        var scenario = Arrange();
        var cancelResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => cancelResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CardA)));

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { true }, cancelResults);
        Assert.False(result.CancelAction);
        Assert.Equivalent(new[] { scenario.CardA }, result.CancelledOnCards);
        Assert.Empty(result.CancelledOnCharacters);
    }

    [Fact]
    public async Task ReturnFalseWhenCancellingTheSameTargetAgain()
    {
        // Scenario (per developer): two interrupts both cancel the deletion for Digimon A.
        // Expected: the first succeeds, the second returns false, and A is recorded once.
        var scenario = Arrange();
        var cancelResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => cancelResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CharacterA)));
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => cancelResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CharacterA)));

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { true, false }, cancelResults);
        Assert.Equal(1, result.CancelledOnCharacters.Count(id => id.Equals(scenario.CharacterA)));
    }

    [Fact]
    public async Task RecordEachTargetWhenDifferentInterruptsCancelDifferentTargets()
    {
        // Scenario (per developer): one interrupt cancels the deletion for A and another cancels it for B.
        // Expected: both calls succeed, both targets are marked cancelled, and the whole event is not cancelled.
        var scenario = Arrange();
        var cancelResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => cancelResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CharacterA)));
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => cancelResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CharacterB)));

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { true, true }, cancelResults);
        Assert.False(result.CancelAction);
        Assert.Equivalent(new[] { scenario.CharacterA, scenario.CharacterB }, result.CancelledOnCharacters);
    }

    [Fact]
    public async Task ReturnFalseWhenCancellingATargetAfterTheWholeEventWasCancelled()
    {
        // Scenario (per developer): an interrupt cancels the whole deletion, then another tries to cancel it for A.
        // Expected: the per-target cancel returns false (there is nothing left to cancel), and each target is
        // recorded exactly once.
        var scenario = Arrange();
        var wholeResults = new List<bool>();
        var targetResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => wholeResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted)));
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => targetResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CharacterA)));

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { true }, wholeResults);
        Assert.Equal(new[] { false }, targetResults);
        Assert.Equal(1, result.CancelledOnCharacters.Count(id => id.Equals(scenario.CharacterA)));
        Assert.Equal(1, result.CancelledOnCharacters.Count(id => id.Equals(scenario.CharacterB)));
    }

    [Fact]
    public async Task CancelTheRemainingTargetsWhenTheWholeEventIsCancelledAfterATargetWas()
    {
        // Scenario (per developer): an interrupt cancels the deletion for A, then another cancels the whole deletion.
        // Expected: both succeed, the whole event is cancelled, and A is recorded once alongside B (no duplicate).
        var scenario = Arrange();
        var targetResults = new List<bool>();
        var wholeResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => targetResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CharacterA)));
        RegisterInterrupt(scenario, TriggerEvent.Deleted,
            () => wholeResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted)));

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { true }, targetResults);
        Assert.Equal(new[] { true }, wholeResults);
        Assert.True(result.CancelAction);
        Assert.Equal(1, result.CancelledOnCharacters.Count(id => id.Equals(scenario.CharacterA)));
        Assert.Equal(1, result.CancelledOnCharacters.Count(id => id.Equals(scenario.CharacterB)));
    }

    // ---- Wrong event, or no window ----

    [Fact]
    public async Task ReturnFalseWhenCancellingADifferentEventThanTheOneInterrupted()
    {
        // Scenario (per developer): an interrupt on Deleted tries to cancel Played, for the whole event and for a target.
        // Expected: both calls fail and nothing in the Deleted window is cancelled.
        var scenario = Arrange();
        var cancelResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Deleted, () =>
        {
            cancelResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Played));
            cancelResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Played, scenario.CharacterA));
            cancelResults.Add(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Played, scenario.CardA));
        });

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);

        Assert.Equal(new[] { false, false, false }, cancelResults);
        Assert.False(result.CancelAction);
        Assert.Empty(result.CancelledOnCharacters);
        Assert.Empty(result.CancelledOnCards);
    }

    [Fact]
    public void ReturnFalseWithoutThrowingWhenNoWindowIsOpen()
    {
        // Scenario (per developer): the accessors are called while no interrupt window is open.
        // Expected: all return false. They must not throw on the empty window stack.
        var scenario = Arrange();

        Assert.False(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted));
        Assert.False(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CharacterA));
        Assert.False(scenario.Handler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CardA));
        Assert.False(scenario.Handler.ReducePaidCost(TriggerEvent.Played, 1));
    }

    // ---- Cost reduction ----

    [Fact]
    public async Task AccumulateReductionsFromEveryInterruptInTheSameWindow()
    {
        // Scenario (per developer): two interrupts on Played reduce the paid cost by 1 and by 2.
        // Expected: both succeed and the returned information reports a total reduction of 3.
        var scenario = Arrange();
        var reduceResults = new List<bool>();
        RegisterInterrupt(scenario, TriggerEvent.Played,
            () => reduceResults.Add(scenario.Handler.ReducePaidCost(TriggerEvent.Played, 1)));
        RegisterInterrupt(scenario, TriggerEvent.Played,
            () => reduceResults.Add(scenario.Handler.ReducePaidCost(TriggerEvent.Played, 2)));

        var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Played), CancellationToken.None);

        Assert.Equal(new[] { true, true }, reduceResults);
        Assert.Equal(3, result.ReducePaidCost);
    }

    /// <summary>
    /// Registers an Immediate ability on <paramref name="triggerEvent"/> to Digimon A. It is always eligible,
    /// because every event the scenario builds targets that Digimon.
    /// </summary>
    private static void RegisterInterrupt(Scenario scenario, TriggerEvent triggerEvent, Action operation)
    {
        var abilityRepository = scenario.AbilityRepository;
        var abilityId = abilityRepository.CreateAbility(scenario.CardA);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Immediate);
        abilityRepository.SetEvent(abilityId, triggerEvent);
        abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            operation();
            return 0;
        });
        abilityRepository.RegisterAbility(abilityId, scenario.CharacterA);
    }

    private static Scenario Arrange()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        var (cardA, characterA) = CreateDigimon(setup, player, "BT1-001");
        var (cardB, characterB) = CreateDigimon(setup, player, "BT1-002");

        // Several interrupts can be eligible in one window, so the player is asked for the order.
        // The mock always picks the first offered, which keeps registration order.
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        // Resolve the registered handler, which is the same instance the Action services use.
        var handler = setup.GetRequiredService<IInterruptiveHandler>();

        return new Scenario(handler, setup.GetRequiredService<IAbilityRepository>(), cardA, characterA, cardB, characterB);
    }

    private static (GameCardId CardId, GameCharacterId CharacterId) CreateDigimon(
        PuzzleHandlerMockCreation setup,
        Player player,
        string setId)
    {
        var card = new Card
        {
            SetId = setId,
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            DP = 1000,
        };
        var cardId = setup.PuzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
        var characterId = setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
        return (cardId, characterId);
    }

    private sealed record Scenario(
        IInterruptiveHandler Handler,
        IAbilityRepository AbilityRepository,
        GameCardId CardA,
        GameCharacterId CharacterA,
        GameCardId CardB,
        GameCharacterId CharacterB)
    {
        /// <summary>
        /// Builds an event that targets both Digimon and both of their cards, so Digimon A's abilities are eligible.
        /// </summary>
        public EventProperties Event(TriggerEvent triggerEvent) => new()
        {
            TriggerEvent = triggerEvent,
            TargetCards = [CardA, CardB],
            TargetCharacters = [CharacterA, CharacterB],
            EventReason = Reason.None,
        };
    }
}