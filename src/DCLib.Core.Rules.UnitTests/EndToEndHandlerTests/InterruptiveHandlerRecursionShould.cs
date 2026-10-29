namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityActivationService.Activate;
using Abstractions.Exceptions;
using Abstractions.Models;
using BaseQueryServices.Abilities;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using InterruptiveHandler;
using Mocking;
using NSubstitute;
using Rules.Repositories.GameStateRepository;
using Xunit;

/// <summary>
/// Coverage for the nested interrupt window depth limit of <c>InterruptiveHandler</c>.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-10-29):
/// <list type="bullet">
/// <item><description>The limit is a constant of 32 nested windows.</description></item>
/// <item><description>When opening a window would exceed the limit, the handler throws <see cref="InvalidGameStateException"/>.</description></item>
/// <item><description>These tests drive the handler directly with real repositories and chained Immediate abilities.
/// They do not go through PuzzleHandler yet, because nothing calls the handler yet.</description></item>
/// </list>
/// Depth is the number of windows open at the same time, including the one being opened. A chain of N
/// abilities, where each one's operation opens the next window, opens N + 1 windows: one per ability,
/// plus the final window that finds nothing eligible. The limit semantics are mine to confirm.
/// </remarks>
public class InterruptiveHandlerRecursionShould
{
    /// <summary>Mirrors the handler's depth limit (developer requirement: 32).</summary>
    private const int MaximumNestedWindows = 32;

    [Fact]
    public async Task ActivateEveryAbilityWhenNestedWindowsStayWithinTheLimit()
    {
        // Scenario (per developer): a chain of interrupts nests windows up to, and including, the limit.
        // Expected: all abilities activate and no exception is thrown.
        var activations = new List<int>();
        var chainLength = MaximumNestedWindows - 1; // N abilities open N + 1 windows, so this is exactly the limit.
        var scenario = Arrange(chainLength, activations);

        await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event, CancellationToken.None);

        Assert.Equal(Enumerable.Range(0, chainLength), activations);

        // Each window had exactly one eligible ability, so the player was never asked to choose.
        await scenario.GameMessageService.DidNotReceive()
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ThrowInvalidGameStateExceptionWhenNestedWindowsExceedTheLimit()
    {
        // Scenario (per developer): a chain of interrupts needs one window more than the limit allows.
        // Expected: the engine throws InvalidGameStateException instead of recursing further.
        var activations = new List<int>();
        var chainLength = MaximumNestedWindows; // N abilities open N + 1 windows, one over the limit.
        var scenario = Arrange(chainLength, activations);

        await Assert.ThrowsAsync<InvalidGameStateException>(
            () => scenario.Handler.TriggerInterruptiveAbilities(scenario.Event, CancellationToken.None));
    }

    [Fact]
    public async Task NotLeaveWindowsOpenAfterTheLimitIsExceeded()
    {
        // Scenario (per developer invariant: each window is closed in try/finally):
        // after the limit exception, the handler must be usable again.
        // Expected: a later, independent window opens normally. If the failed windows leaked, the stack would
        // still be at the limit and this call would throw too.
        var activations = new List<int>();
        var scenario = Arrange(MaximumNestedWindows, activations);
        await Assert.ThrowsAsync<InvalidGameStateException>(
            () => scenario.Handler.TriggerInterruptiveAbilities(scenario.Event, CancellationToken.None));

        // An event with no immediate abilities registered.
        var unrelatedEvent = scenario.Event with { TriggerEvent = TriggerEvent.Played };
        var result = await scenario.Handler.TriggerInterruptiveAbilities(unrelatedEvent, CancellationToken.None);

        Assert.Equal(TriggerEvent.Played, result.TriggerEvent);
    }

    /// <summary>
    /// Registers <paramref name="chainLength"/> distinct Immediate abilities on one event. Ability i is only
    /// eligible when the chain is at step i, and its operation advances the chain and opens the next window.
    /// Every window therefore has exactly one eligible ability.
    /// </summary>
    private static Scenario Arrange(int chainLength, List<int> activations)
    {
        var setup = PuzzleHandlerMockCreation.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var abilityRepository = setup.GetRequiredService<IAbilityRepository>();

        puzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        var card = new Card
        {
            SetId = "BT1-001",
            CardType = CardTypes.Digimon,
            Colour = Colour.Red,
            CardName = 1,
            PlayCost = 2,
            DP = 1000,
        };
        var cardId = puzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
        var characterId = puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);

        var handler = new InterruptiveHandler(
            setup.GetRequiredService<IAbilityActivateService>(),
            abilityRepository,
            setup.GetRequiredService<IGameStateRepository>(),
            setup.MockGameMessageService,
            setup.GetRequiredService<IQueryAbilityService>());

        var eventProperties = new EventProperties
        {
            TriggerEvent = TriggerEvent.Deleted,
            TargetCharacters = [characterId],
            EventReason = Reason.None,
        };

        var step = 0;
        for (var i = 0; i < chainLength; i++)
        {
            var index = i;
            var abilityId = abilityRepository.CreateAbility(cardId);
            abilityRepository.SetAbilityType(abilityId, AbilityType.Immediate);
            abilityRepository.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Character);
            abilityRepository.SetEvent(abilityId, TriggerEvent.Deleted);
            abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => step == index);
            abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
            {
                activations.Add(index);
                step++;

                // Operation delegates are synchronous today, so block on the nested window. With a single
                // eligible ability no player choice is awaited, so the task completes synchronously.
                // This workaround goes away once Operation becomes Task-returning.
                handler.TriggerInterruptiveAbilities(eventProperties, CancellationToken.None).GetAwaiter().GetResult();
                return 0;
            });
            abilityRepository.RegisterAbility(abilityId, cardId);
        }

        return new Scenario(handler, eventProperties, setup.MockGameMessageService);
    }

    private sealed record Scenario(
        InterruptiveHandler Handler,
        EventProperties Event,
        DCLib.Core.Rules.Abstractions.Services.GameMessageService.IGameMessageService GameMessageService);
}