#if PLAY_STEPS
namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AbilityActivationService.Activate;
using AbilityStateServices.AbilityStep;
using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Services.AbilityService;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using GameplayServices.Play;
using GameplayServices.Step;
using Mocking;

/// <summary>
/// Steps: an ability records plays/procedures instead of performing them, then explicitly executes them
/// together. Developer requirements: execution is an explicit call; the end of ActivateAbility flushes
/// (discards, never executes) leftover steps; merged steps pay and play as one event.
/// </summary>
public class StepExecutionShould
{
    private static readonly Player Player0 = new(0);

    private sealed class Scenario
    {
        public required PuzzleHandlerMockCreation Setup { get; init; }
        public required GameCardId HandlerCard { get; init; }
        public required GameCardId CardA { get; init; }
        public required GameCardId CardB { get; init; }
        public required AbilityId AbilityId { get; init; }
    }

    private static Card Digimon(string setId, short playCost) => new()
    {
        SetId = setId,
        CardType = CardTypes.Digimon,
        Colour = Colour.Red,
        CardName = 1,
        PlayCost = playCost,
        DP = 1000,
    };

    /// <summary>
    /// Three cards in hand (A costs 3, B costs 2, plus a handler card), memory 10, and a Manual ability on the
    /// handler card whose Operation is <paramref name="operation"/>.
    /// </summary>
    private static Scenario CreateScenario(
        Func<PlayCardService, IStepExecutionService, GameCard, GameCard, Task<int>> operation)
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(Player0, 10);

        var handlerCard = setup.PuzzleHandler.AddCardToLocation(Player0, Digimon("TEST-000", 0), Location.Hand);
        var cardA = setup.PuzzleHandler.AddCardToLocation(Player0, Digimon("TEST-001", 3), Location.Hand);
        var cardB = setup.PuzzleHandler.AddCardToLocation(Player0, Digimon("TEST-002", 2), Location.Hand);

        var playCardService = setup.GetRequiredService<PlayCardService>();
        var stepExecutionService = setup.GetRequiredService<IStepExecutionService>();
        var gameCardRepository = setup.GetRequiredService<IGameCardRepository>();
        var abilityService = setup.GetRequiredService<IAbilityService>();

        var abilityId = abilityService.CreateAbility(handlerCard);
        abilityService.SetAbilityType(abilityId, AbilityType.Manual);
        abilityService.SetLocation(abilityId, Location.Hand);
        abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _, _) =>
            operation(
                playCardService,
                stepExecutionService,
                gameCardRepository.Get(cardA)!,
                gameCardRepository.Get(cardB)!));
        abilityService.RegisterAbility(abilityId, handlerCard);

        return new Scenario { Setup = setup, HandlerCard = handlerCard, CardA = cardA, CardB = cardB, AbilityId = abilityId };
    }

    private static async Task Activate(Scenario scenario)
    {
        var ability = scenario.Setup.GetRequiredService<IAbilityRepository>().GetRegisteredAbilityById(scenario.AbilityId)!;
        await scenario.Setup.GetRequiredService<IAbilityActivateService>().ActivateAbility(ability);
    }

    private static bool IsPlayed(Scenario scenario, GameCardId card) =>
        scenario.Setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(card) is not null;

    private static int Memory(Scenario scenario) =>
        scenario.Setup.GetRequiredService<IGameStateRepository>().GetMemory(Player0);

    [Fact]
    public async Task RecordingAPlayStep_DoesNotPlayOrPayUntilExecuted()
    {
        // Requirement: recording a step only stores parameters; nothing is played or paid.
        var playedWhileRecording = true;
        var memoryWhileRecording = -1;
        Scenario? scenario = null;
        scenario = CreateScenario((playCards, _, a, _) =>
        {
            playCards.AddPlayStep([a], Player0);
            playedWhileRecording = IsPlayed(scenario!, a.GlobalId);
            memoryWhileRecording = Memory(scenario!);
            return Task.FromResult(1);
        });

        await Activate(scenario);

        Assert.False(playedWhileRecording);
        Assert.Equal(10, memoryWhileRecording);
    }

    [Fact]
    public async Task ExecutingSteps_MergesPlayStepsIntoOneEventAndPaysTheCombinedCost()
    {
        // Requirement: steps of the same kind are performed together as one event.
        // A (cost 3) + B (cost 2) played from memory 10 => both played, 5 memory paid, one merged group.
        var groups = -1;
        var scenario = CreateScenario(async (playCards, steps, a, b) =>
        {
            playCards.AddPlayStep([a], Player0);
            playCards.AddPlayStep([b], Player0);
            groups = await steps.ExecuteSteps();
            return 1;
        });

        await Activate(scenario);

        Assert.Equal(1, groups);
        Assert.True(IsPlayed(scenario, scenario.CardA));
        Assert.True(IsPlayed(scenario, scenario.CardB));
        Assert.Equal(5, Memory(scenario));
    }

    [Fact]
    public async Task ExecutingSteps_SumsOverrideCostsOfMergedPlaySteps()
    {
        // Requirement: override costs of merged steps are summed (1 + 2 = 3 paid instead of the printed 5).
        var scenario = CreateScenario(async (playCards, steps, a, b) =>
        {
            playCards.AddPlayStep([a], Player0, overrideMemoryCost: 1);
            playCards.AddPlayStep([b], Player0, overrideMemoryCost: 2);
            await steps.ExecuteSteps();
            return 1;
        });

        await Activate(scenario);

        Assert.True(IsPlayed(scenario, scenario.CardA));
        Assert.True(IsPlayed(scenario, scenario.CardB));
        Assert.Equal(7, Memory(scenario));
    }

    [Fact]
    public async Task ExecutingStepsTwice_OnlyPerformsThemOnce()
    {
        // Requirement: executing takes the steps, so a second execute has nothing to do.
        var firstGroups = -1;
        var secondGroups = -1;
        var scenario = CreateScenario(async (playCards, steps, a, _) =>
        {
            playCards.AddPlayStep([a], Player0);
            firstGroups = await steps.ExecuteSteps();
            secondGroups = await steps.ExecuteSteps();
            return 1;
        });

        await Activate(scenario);

        Assert.Equal(1, firstGroups);
        Assert.Equal(0, secondGroups);
        Assert.Equal(7, Memory(scenario));
    }

    [Fact]
    public async Task FinishingActivation_DiscardsUnexecutedStepsWithoutExecutingThem()
    {
        // Requirement: the end of ActivateAbility flushes leftover steps with no execution.
        var scenario = CreateScenario((playCards, _, a, _) =>
        {
            playCards.AddPlayStep([a], Player0);
            return Task.FromResult(1);
        });

        await Activate(scenario);

        Assert.False(IsPlayed(scenario, scenario.CardA));
        Assert.Equal(10, Memory(scenario));
        Assert.Empty(scenario.Setup.GetRequiredService<IAbilityStepService>().TakeSteps(scenario.AbilityId));
    }

    [Fact]
    public void RecordingAStepOutsideAnActivatingAbility_Throws()
    {
        // A step must belong to an activating ability; there is no owner otherwise.
        var scenario = CreateScenario((_, _, _, _) => Task.FromResult(1));
        var playCardService = scenario.Setup.GetRequiredService<PlayCardService>();
        var card = scenario.Setup.GetRequiredService<IGameCardRepository>().Get(scenario.CardA)!;

        Assert.Throws<InvalidGameOperationException>(() => playCardService.AddPlayStep([card], Player0));
    }
}

#endif
