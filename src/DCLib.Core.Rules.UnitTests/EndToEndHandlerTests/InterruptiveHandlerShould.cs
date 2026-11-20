namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Exceptions;
using Abstractions.Models;
using AtomicActions.Move;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.InterruptiveHandler;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using DerivedQueryServices.Characters;
using Mocking;
using NSubstitute;
using Xunit;

/// <summary>
/// End-to-end scenarios for interrupting <c>MoveZoneService.DeleteCharacters</c>, driven from
/// <c>PuzzleHandler.HandleAsync</c>. Every deletion here comes from the rules check: Digimon with 0 DP are
/// deleted together in one batch, which opens one interrupt window for all of them.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-10-30):
/// <list type="bullet">
/// <item><description>Interrupt windows nest up to 50 deep. One more throws <see cref="InvalidGameStateException"/>.</description></item>
/// <item><description>An interrupt can cancel the whole deletion, or the deletion of one character. Cancelled characters stay on the field
/// and their [Deleted] triggers do not fire. The other characters are still deleted.</description></item>
/// <item><description>Cancelling does not stop the other interrupts triggered by the same event.</description></item>
/// <item><description>A character that cannot be deleted is not a target of the interrupt window, so its interrupts do not run.</description></item>
/// </list>
/// Because the rules check runs again on later passes, a cancelled 0-DP Digimon is attempted again. The assertions
/// therefore check where characters end up and whether an interrupt ran, not how many times it ran.
/// Operation delegates are synchronous, so the nested deletions in the recursion scenarios block on the returned task.
/// That is safe because no player choice is awaited (the mock answers synchronously).
/// </remarks>
public class DeleteCharactersInterruptionScenarios
{
    /// <summary>Mirrors the handler's depth limit (developer requirement: 50).</summary>
    private const int MaximumNestedWindows = 50;

    [Fact]
    public async Task DeleteCharactersShould_NotDeleteAnyCharacterWhenAnInterruptCancelsTheWholeEvent()
    {
        // Scenario (per developer): two 0-DP Digimon (A and B) are deleted by the rules check. An interrupt on A
        // cancels the whole deletion. An interrupt on B only records that it ran.
        // Expected: neither Digimon is deleted, neither fires a [Deleted] trigger, and B's interrupt still ran.
        var scenario = CreateScenario(0, 0);
        var interruptiveHandler = scenario.Setup.GetRequiredService<IInterruptiveHandler>();
        var interruptOnBRan = false;
        var observedDeletions = new List<GameCharacterId>();
        AddInterrupt(scenario, 0, () => interruptiveHandler.CancelInterruptingEvent(TriggerEvent.Deleted));
        AddInterrupt(scenario, 1, () => interruptOnBRan = true);
        AddDeletionObserver(scenario, 0, observedDeletions);
        AddDeletionObserver(scenario, 1, observedDeletions);

        await scenario.Setup.PuzzleHandler.HandleAsync();

        AssertOnField(scenario, 0);
        AssertOnField(scenario, 1);
        Assert.True(interruptOnBRan);
        Assert.Empty(observedDeletions);
    }

    [Fact]
    public async Task DeleteCharactersShould_DeleteOnlyTheOtherCharactersWhenAnInterruptCancelsOneTarget()
    {
        // Scenario (per developer): two 0-DP Digimon (A and B) are deleted by the rules check. An interrupt on A
        // cancels the deletion for A only.
        // Expected: A stays on the field and does not fire a [Deleted] trigger. B is deleted and fires its trigger.
        var scenario = CreateScenario(0, 0);
        var interruptiveHandler = scenario.Setup.GetRequiredService<IInterruptiveHandler>();
        var observedDeletions = new List<GameCharacterId>();
        AddInterrupt(scenario, 0, () => interruptiveHandler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, scenario.CharacterIds[0]));
        AddDeletionObserver(scenario, 0, observedDeletions);
        AddDeletionObserver(scenario, 1, observedDeletions);

        await scenario.Setup.PuzzleHandler.HandleAsync();

        AssertOnField(scenario, 0);
        AssertDeleted(scenario, 1);
        Assert.DoesNotContain(scenario.CharacterIds[0], observedDeletions);
        Assert.Contains(scenario.CharacterIds[1], observedDeletions);
    }

    [Fact]
    public async Task DeleteCharactersShould_DeleteTheCharacterWhenTheInterruptDoesNotCancelIt()
    {
        // Scenario (per developer): a 0-DP Digimon has an interrupt that does not cancel anything.
        // Expected: the interrupt runs while the Digimon is still on the field (interrupts run before the deletion
        // is applied), and the Digimon is then deleted. This is the control for the cancel scenarios.
        var scenario = CreateScenario(0);
        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        var wasOnFieldWhenInterruptRan = new List<bool>();
        AddInterrupt(scenario, 0, () => wasOnFieldWhenInterruptRan.Add(
            fieldRepository.GetCharactersInBattleArea(new Player(0)).Contains(scenario.CharacterIds[0])));

        await scenario.Setup.PuzzleHandler.HandleAsync();

        Assert.NotEmpty(wasOnFieldWhenInterruptRan);
        Assert.All(wasOnFieldWhenInterruptRan, Assert.True);
        AssertDeleted(scenario, 0);
    }

    [Fact]
    public async Task DeleteCharactersShould_NotInterruptOrDeleteACharacterThatCannotBeDeleted()
    {
        // Scenario (per developer): two 0-DP Digimon (A and B) are deleted by the rules check, but A has a
        // [Cannot be deleted] effect. Both have an interrupt that records that it ran.
        // Expected: A is filtered out before the window opens, so its interrupt does not run and A stays on the
        // field. B's interrupt runs and B is deleted.
        var scenario = CreateScenario(0, 0);
        var interruptOnARan = false;
        var interruptOnBRan = false;
        AddCannotDeleteEffect(scenario, 0);
        AddInterrupt(scenario, 0, () => interruptOnARan = true);
        AddInterrupt(scenario, 1, () => interruptOnBRan = true);

        await scenario.Setup.PuzzleHandler.HandleAsync();

        AssertOnField(scenario, 0);
        AssertDeleted(scenario, 1);
        Assert.False(interruptOnARan);
        Assert.True(interruptOnBRan);
    }

    [Fact]
    public async Task DeleteCharactersShould_DeleteEveryCharacterWhenInterruptsNestUpToTheLimit()
    {
        // Scenario (per developer): the rules check deletes a 0-DP Digimon. Its interrupt deletes the next Digimon,
        // whose interrupt deletes the next, and so on. Windows nest up to the limit and no further.
        // Expected: the game runs to the end, every interrupt ran in order, and every Digimon in the chain is deleted.
        var activations = new List<int>();
        var chainLength = MaximumNestedWindows - 1; // N interrupts open N + 1 windows, exactly the limit.
        var scenario = CreateChain(chainLength, activations);

        await scenario.Setup.PuzzleHandler.HandleAsync();

        Assert.Equal(Enumerable.Range(0, chainLength), activations);
        for (var i = 0; i <= chainLength; i++)
        {
            AssertDeleted(scenario, i);
        }
    }
 
    [Fact]
    public async Task DeleteCharactersShould_SkipTheInterruptsBeyondTheLimitAndNotThrow()
    {
        // Scenario (per developer): the same chain has one interrupt more than the limit allows, so the last interrupt
        // would need a window one deeper than the limit.
        // Expected: nothing is thrown. The window beyond the limit is silently skipped, so the last interrupt does not run,
        // and so the Digimon it would have deleted stays on the field. Every deletion before it still happens.
        var activations = new List<int>();
        var chainLength = MaximumNestedWindows + 1; // The last interrupt would need window N + 1 of a limit of N.
        var scenario = CreateChain(chainLength, activations);
 
        await scenario.Setup.PuzzleHandler.HandleAsync();
 
        Assert.Equal(Enumerable.Range(0, MaximumNestedWindows), activations);
        for (var i = 0; i <= MaximumNestedWindows; i++)
        {
            AssertDeleted(scenario, i);
        }
 
        AssertOnField(scenario, MaximumNestedWindows + 1);
    }

    private static void AssertOnField(Scenario scenario, int index)
    {
        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.Contains(scenario.CharacterIds[index], fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.DoesNotContain(scenario.CardIds[index], fieldRepository.GetCardsInTrash(new Player(0)));
    }

    private static void AssertDeleted(Scenario scenario, int index)
    {
        var fieldRepository = scenario.Setup.GetRequiredService<IGameFieldRepository>();
        Assert.DoesNotContain(scenario.CharacterIds[index], fieldRepository.GetCharactersInBattleArea(new Player(0)));
        Assert.Contains(scenario.CardIds[index], fieldRepository.GetCardsInTrash(new Player(0)));
    }

    /// <summary>
    /// Puts one Digimon on the field for each DP value, in the main phase, with the player passing the turn when
    /// asked and the first offered ability chosen when there is a choice.
    /// </summary>
    private static Scenario CreateScenario(params int[] dpValues)
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();

        var player = new Player(0);
        var cardIds = new List<GameCardId>();
        var characterIds = new List<GameCharacterId>();
        for (var i = 0; i < dpValues.Length; i++)
        {
            var card = new Card
            {
                SetId = $"DELETE-{i}",
                CardType = CardTypes.Digimon,
                Colour = Colour.Red,
                CardName = 1,
                PlayCost = 2,
                DP = dpValues[i],
            };
            var cardId = setup.PuzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
            cardIds.Add(cardId);
            characterIds.Add(setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea));
        }

        var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
        gameStateRepository.AdvanceToPhase(TurnPhase.Main);
        gameStateRepository.IncrementPhaseStep();
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(
                Arg.Any<Player>(),
                Arg.Any<IEnumerable<IGameStateAction>>(),
                Arg.Any<CancellationToken>())
            .Returns(new PassTurnAction());
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));

        return new Scenario(setup, cardIds, characterIds);
    }

    /// <summary>
    /// Builds <paramref name="chainLength"/> + 1 Digimon. The first has 0 DP, so the rules check deletes it. Digimon i has an
    /// Immediate [Deleted] interrupt that is only eligible at step i, and its operation deletes Digimon i + 1, which opens
    /// the next window. Every window therefore has exactly one eligible interrupt and the player is never asked to choose.
    /// </summary>
    private static Scenario CreateChain(int chainLength, List<int> activations)
    {
        var dpValues = new int[chainLength + 1];
        Array.Fill(dpValues, 5000); // Only the first Digimon is deleted by the rules check.
        dpValues[0] = 0;
        var scenario = CreateScenario(dpValues);

        var moveZoneService = scenario.Setup.GetRequiredService<MoveZoneService>();
        var queryCharacterService = scenario.Setup.GetRequiredService<IQueryCharacterService>();
        var step = 0;
        for (var i = 0; i < chainLength; i++)
        {
            var index = i;
            AddInterrupt(
                scenario,
                index,
                () =>
                {
                    activations.Add(index);
                    step++;

                    // Deleting the next Digimon opens the next interrupt window. Operation is synchronous, so block
                    // on the task. Do not discard it, or an exception from a nested window would be swallowed.
                    var next = queryCharacterService.GetCharacter(scenario.CharacterIds[index + 1])
                               ?? throw new InvalidOperationException($"Character {scenario.CharacterIds[index + 1]} not found.");
                    moveZoneService.DeleteCharacters([next], Reason.None).GetAwaiter().GetResult();
                },
                () => step == index);
        }

        return scenario;
    }

    /// <summary>
    /// Registers an Immediate [Deleted] interrupt to the Digimon at <paramref name="index"/>. It is eligible whenever
    /// that Digimon is a target of the deletion, and <paramref name="condition"/> (always true by default) holds.
    /// </summary>
    private static void AddInterrupt(Scenario scenario, int index, Action operation, Func<bool>? condition = null)
    {
        var abilityRepository = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilityRepository.CreateAbility(scenario.CardIds[index]);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Immediate);
        abilityRepository.SetEvent(abilityId, TriggerEvent.Deleted);
        abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => condition?.Invoke() ?? true);
        abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            operation();
            return Task.FromResult(0);
        });
        abilityRepository.RegisterAbility(abilityId, scenario.CharacterIds[index]);
    }

    /// <summary>
    /// Registers a Triggered [Deleted] ability to the Digimon at <paramref name="index"/> that records the Digimon
    /// whenever the event that triggered it targets that Digimon. It shows which Digimon the Deleted event reached.
    /// </summary>
    private static void AddDeletionObserver(Scenario scenario, int index, List<GameCharacterId> observed)
    {
        var abilityRepository = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var characterId = scenario.CharacterIds[index];
        var abilityId = abilityRepository.CreateAbility(scenario.CardIds[index]);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityRepository.SetEvent(abilityId, TriggerEvent.Deleted);
        abilityRepository.SetCondition(abilityId, (_, _, _, targets, _, triggerEvent, _, _) =>
        {
            if (triggerEvent is TriggerEvent.Deleted && targets.Contains(characterId))
            {
                observed.Add(characterId);
            }

            return true;
        });
        abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) => Task.FromResult(0));
        abilityRepository.RegisterAbility(abilityId, characterId);
    }

    /// <summary>Gives the Digimon at <paramref name="index"/> a continuous [Cannot be deleted] effect.</summary>
    private static void AddCannotDeleteEffect(Scenario scenario, int index)
    {
        var abilityRepository = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilityRepository.CreateAbility(scenario.CardIds[index]);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Continuous);
        abilityRepository.SetLocation(abilityId, Location.BattleArea);
        abilityRepository.SetEffect(abilityId, AppliedEffect.CannotDelete);
        abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
        abilityRepository.SetValue(abilityId, (_, _, _, _, _, _) => 1);
        abilityRepository.RegisterAbility(abilityId, scenario.CharacterIds[index]);
    }

    private sealed record Scenario(
        PuzzleHandlerMockCreation Setup,
        IReadOnlyList<GameCardId> CardIds,
        IReadOnlyList<GameCharacterId> CharacterIds);
}