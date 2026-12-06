namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Delegates;
using Abstractions.Services.AbilityService;
using Abstractions.Services.GameStateService;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.InterruptiveHandler;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using Mocking;
using NSubstitute;

/// <summary>
/// Scenarios for <see cref="IGameStateService.PerformProcedure"/>: performing a card's Procedure from a trigger event and a reason modifier,
/// instead of from an ability.
/// </summary>
/// <remarks>
/// Every scenario has a player 0 with a Digimon on the field, a handler card in the hand that registers the Procedure, and another card in the hand
/// that an effect can supply as a target card. Player 0 has 10 memory. Procedures are registered as Digivolved with the DNA Digivolve reason.
/// </remarks>
public sealed class PerformProcedureShould
{
    private static readonly Player Player0 = new(0);

    [Fact]
    public async Task NoProcedureMatchesTheEventAndReason_ReturnFalseWithoutRunningAnOperation()
    {
        // Requirement: Only a Procedure registered for the trigger event and reason modifier that is asked for can be performed.
        var scenario = CreateScenario();
        var operation = new RecordingOperation();
        RegisterProcedure(scenario, memoryCost: 0, operation, reason: Reason.Rule);

        var result = await Perform(scenario, Reason.DnaDigivolve);

        Assert.False(result);
        Assert.Equal(0, operation.Runs);
    }

    [Fact]
    public async Task MatchingProcedure_RunItsOperationPayItsCostAndReturnTrue()
    {
        // Requirement: A valid Procedure pays its memory cost, runs its operation, and the performing succeeds.
        var scenario = CreateScenario();
        var operation = new RecordingOperation();
        RegisterProcedure(scenario, memoryCost: 3, operation);

        var result = await Perform(scenario, Reason.DnaDigivolve);

        Assert.True(result);
        Assert.Equal(1, operation.Runs);
        Assert.Equal(7, GetMemory(scenario));
    }

    [Fact]
    public async Task CostCannotBePaid_ReturnFalseWithoutPayingOrRunningTheOperation()
    {
        // Requirement: If the cost cannot be paid nothing is paid and the operation does not run.
        // At memory 0 a cost of 10 can be paid (memory can go down to -10), so 11 is the first cost that cannot.
        var scenario = CreateScenario();
        scenario.Setup.GetRequiredService<IGameStateRepository>().SetMemory(Player0, 0);
        var operation = new RecordingOperation();
        RegisterProcedure(scenario, memoryCost: 11, operation);

        var result = await Perform(scenario, Reason.DnaDigivolve);

        Assert.False(result);
        Assert.Equal(0, operation.Runs);
        Assert.Equal(0, GetMemory(scenario));
    }

    [Fact]
    public async Task OverrideCostGiven_PayTheOverrideInsteadOfTheProcedureCost()
    {
        // Requirement: An override cost replaces the memory cost of the Procedure.
        var scenario = CreateScenario();
        RegisterProcedure(scenario, memoryCost: 3, new RecordingOperation());

        var result = await Perform(scenario, Reason.DnaDigivolve, overrideCost: 1);

        Assert.True(result);
        Assert.Equal(9, GetMemory(scenario));
    }

    [Fact]
    public async Task OperationDoesNotSucceed_ReturnFalseAndDoNotRaiseTheEvent()
    {
        // Requirement: The event is only raised when the operation succeeds (its result is above 0).
        var scenario = CreateScenario();
        var observed = AddDigivolvedObserver(scenario);
        RegisterProcedure(scenario, memoryCost: 0, new RecordingOperation(result: 0));

        var result = await Perform(scenario, Reason.DnaDigivolve);

        Assert.False(result);
        Assert.Empty(observed);
    }

    [Fact]
    public async Task OperationSucceeds_RaiseTheEventForTheHandlerTheSuppliedCardAndTheCharacter()
    {
        // Requirement: A successful Procedure raises its event, and the handler card is one of the target cards of that event (so the
        // handler's own [When Digivolved] style abilities can see it), along with the cards and characters it was performed with.
        var scenario = CreateScenario();
        var observed = AddDigivolvedObserver(scenario);
        RegisterProcedure(scenario, memoryCost: 0, new RecordingOperation());

        var result = await Perform(scenario, Reason.DnaDigivolve, [scenario.SuppliedCard], [scenario.Character]);

        Assert.True(result);
        var raised = Assert.Single(observed);
        Assert.Contains(scenario.Handler, raised.Cards);
        Assert.Contains(scenario.SuppliedCard, raised.Cards);
        Assert.Contains(scenario.Character, raised.Characters);
    }

    [Fact]
    public async Task CardsAndCharactersAreGiven_PassThemToTheOperation()
    {
        // Requirement: The target cards and characters an effect performs the Procedure with are the operation's targets,
        // so a card from the hand can be supplied as one of the materials of a DNA Digivolution.
        var scenario = CreateScenario();
        var operation = new RecordingOperation();
        RegisterProcedure(scenario, memoryCost: 0, operation);

        var result = await Perform(scenario, Reason.DnaDigivolve, [scenario.SuppliedCard], [scenario.Character]);

        Assert.True(result);
        Assert.Contains(scenario.SuppliedCard, operation.Cards);
        Assert.Contains(scenario.Character, operation.Characters);
    }

    [Fact]
    public async Task TargetFunctionRejectsTheCharacter_ReturnFalseWithoutRunningTheOperation()
    {
        // Requirement: Unless the requirements are skipped, every target has to satisfy the Procedure's target function.
        var scenario = CreateScenario();
        var operation = new RecordingOperation();
        RegisterProcedure(scenario, memoryCost: 0, operation, target: (_, _, _, _, _) => false);

        var result = await Perform(scenario, Reason.DnaDigivolve, characters: [scenario.Character]);

        Assert.False(result);
        Assert.Equal(0, operation.Runs);
    }

    [Fact]
    public async Task RequirementsAreSkipped_PerformEvenWhenTheTargetFunctionRejectsTheCharacter()
    {
        // Requirement: Skipping the requirements skips the target function, for an effect that has already checked its targets.
        var scenario = CreateScenario();
        var operation = new RecordingOperation();
        RegisterProcedure(scenario, memoryCost: 0, operation, target: (_, _, _, _, _) => false);

        var result = await Perform(scenario, Reason.DnaDigivolve, characters: [scenario.Character], skipRequirements: true);

        Assert.True(result);
        Assert.Equal(1, operation.Runs);
    }

    [Fact]
    public async Task MoreThanOneProcedureIsValid_TheMatchingPlayerChoosesWhichToPerform()
    {
        // Requirement: If more than one Procedure is valid for the event and reason, the performing player chooses which one is performed.
        var scenario = CreateScenario();
        var firstOperation = new RecordingOperation();
        var secondOperation = new RecordingOperation();
        RegisterProcedure(scenario, memoryCost: 0, firstOperation);
        var second = RegisterProcedure(scenario, memoryCost: 0, secondOperation);
        scenario.Setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<AbilityId?>(second));

        var result = await Perform(scenario, Reason.DnaDigivolve);

        Assert.True(result);
        Assert.Equal(0, firstOperation.Runs);
        Assert.Equal(1, secondOperation.Runs);
        await scenario.Setup.MockGameMessageService.Received(1).ChooseAbility(
            Player0, Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OnlyOneProcedureIsValid_DoNotAskThePlayerToChoose()
    {
        // Requirement: The player is only asked to choose when there is more than one Procedure to choose from.
        var scenario = CreateScenario();
        RegisterProcedure(scenario, memoryCost: 0, new RecordingOperation());

        await Perform(scenario, Reason.DnaDigivolve);

        await scenario.Setup.MockGameMessageService.DidNotReceive().ChooseAbility(
            Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task InterruptCancelsTheHandler_ReturnFalseWithoutPayingOrRunningTheOperation()
    {
        // Requirement: If an interrupt cancels the event for the handler of the Procedure, the Procedure cannot proceed.
        var scenario = CreateScenario();
        var operation = new RecordingOperation();
        RegisterProcedure(scenario, memoryCost: 3, operation);
        var interruptiveHandler = scenario.Setup.GetRequiredService<IInterruptiveHandler>();
        AddInterrupt(scenario, () => interruptiveHandler.CancelInterruptingEventForTarget(TriggerEvent.Digivolved, scenario.Handler));

        var result = await Perform(scenario, Reason.DnaDigivolve);

        Assert.False(result);
        Assert.Equal(0, operation.Runs);
        Assert.Equal(10, GetMemory(scenario));
    }

    [Fact]
    public async Task InterruptReducesThePaidCost_PayTheReducedCost()
    {
        // Requirement: An interrupt can reduce the memory that is paid for the Procedure.
        var scenario = CreateScenario();
        RegisterProcedure(scenario, memoryCost: 3, new RecordingOperation());
        var interruptiveHandler = scenario.Setup.GetRequiredService<IInterruptiveHandler>();
        AddInterrupt(scenario, () => interruptiveHandler.ReducePaidCost(TriggerEvent.Digivolved, 2));

        var result = await Perform(scenario, Reason.DnaDigivolve);

        Assert.True(result);
        Assert.Equal(9, GetMemory(scenario));
    }

    private static Task<bool> Perform(
        Scenario scenario,
        Reason reason,
        IReadOnlyList<GameCardId>? cards = null,
        IReadOnlyList<GameCharacterId>? characters = null,
        bool skipRequirements = false,
        int? overrideCost = null) =>
        scenario.Setup.GetRequiredService<IGameStateService>().PerformProcedure(
            Player0,
            scenario.Handler,
            TriggerEvent.Digivolved,
            reason,
            cards,
            characters ?? [scenario.Character],
            skipRequirements,
            overrideCost);

    private static int GetMemory(Scenario scenario) =>
        scenario.Setup.GetRequiredService<IGameStateRepository>().GetMemory(Player0);

    private static Scenario CreateScenario()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.GetRequiredService<IGameStateRepository>().SetMemory(Player0, 10);

        var characterCard = setup.PuzzleHandler.AddCardToLocation(
            Player0, CreateDigimon("PROC-CHARACTER"), Location.BattleArea | Location.TopCard);
        var character = setup.PuzzleHandler.CreateCharacterOnField(Player0, characterCard, Location.BattleArea);
        var handler = setup.PuzzleHandler.AddCardToLocation(Player0, CreateDigimon("PROC-HANDLER"), Location.Hand);
        var suppliedCard = setup.PuzzleHandler.AddCardToLocation(Player0, CreateDigimon("PROC-SUPPLIED"), Location.Hand);
        return new Scenario(setup, handler, suppliedCard, characterCard, character);
    }

    /// <summary>Registers a Procedure on the handler card, from the hand, that raises Digivolved with the given reason modifier.</summary>
    private static AbilityId RegisterProcedure(
        Scenario scenario,
        int memoryCost,
        RecordingOperation operation,
        TargetFunc? target = null,
        Reason reason = Reason.DnaDigivolve)
    {
        var abilityService = scenario.Setup.GetRequiredService<IAbilityService>();
        var abilityId = abilityService.CreateAbility(scenario.Handler);
        abilityService.SetAbilityType(abilityId, AbilityType.Procedure);
        abilityService.SetEvent(abilityId, TriggerEvent.Digivolved);
        abilityService.SetReasonModifier(abilityId, reason);
        abilityService.SetLocation(abilityId, Location.Hand);
        abilityService.SetTargetLocation(abilityId, Location.BattleArea, Location.Unknown);
        abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        if (target is not null)
        {
            abilityService.SetTarget(abilityId, target);
        }

        abilityService.SetValue(abilityId, (_, _, _, _, _, _) => memoryCost);
        abilityService.SetOperation(abilityId, operation.Run);
        abilityService.RegisterAbility(abilityId, scenario.Handler);
        return abilityId;
    }

    /// <summary>
    /// Registers a Triggered [Digivolved] ability on the Digimon on the field that records the target cards and characters of every
    /// Digivolved event it is triggered by.
    /// </summary>
    private static List<RaisedEvent> AddDigivolvedObserver(Scenario scenario)
    {
        var observed = new List<RaisedEvent>();
        var abilityRepository = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilityRepository.CreateAbility(scenario.CharacterCard);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Triggered);
        abilityRepository.SetEvent(abilityId, TriggerEvent.Digivolved);
        abilityRepository.SetCondition(abilityId, (_, _, cards, characters, _, _, _) =>
        {
            observed.Add(new RaisedEvent(cards.ToList(), characters.ToList()));
            return true;
        });
        abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) => Task.FromResult(0));
        abilityRepository.RegisterAbility(abilityId, scenario.Character);
        return observed;
    }

    /// <summary>Registers an Immediate [Digivolved] ability on the Digimon on the field, which interrupts the event and runs <paramref name="operation"/>.</summary>
    private static void AddInterrupt(Scenario scenario, Action operation)
    {
        var abilityRepository = scenario.Setup.GetRequiredService<IAbilityRepository>();
        var abilityId = abilityRepository.CreateAbility(scenario.CharacterCard);
        abilityRepository.SetAbilityType(abilityId, AbilityType.Immediate);
        abilityRepository.SetEvent(abilityId, TriggerEvent.Digivolved);
        abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _) => true);
        abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
        {
            operation();
            return Task.FromResult(0);
        });
        abilityRepository.RegisterAbility(abilityId, scenario.Character);
    }

    private static Card CreateDigimon(string setId) => new()
    {
        SetId = setId,
        CardType = CardTypes.Digimon,
        CharacterColour = Colour.Red,
        CardName = 1,
        PlayCost = 0,
        Dp = 3000,
    };

    private sealed record Scenario(
        PuzzleHandlerMockCreation Setup,
        GameCardId Handler,
        GameCardId SuppliedCard,
        GameCardId CharacterCard,
        GameCharacterId Character);

    private sealed record RaisedEvent(IReadOnlyList<GameCardId> Cards, IReadOnlyList<GameCharacterId> Characters);

    /// <summary>A Procedure operation that records what it is run with.</summary>
    private sealed class RecordingOperation(int result = 1)
    {
        public int Runs { get; private set; }

        public IReadOnlyList<GameCardId> Cards { get; private set; } = [];

        public IReadOnlyList<GameCharacterId> Characters { get; private set; } = [];

        public Task<int> Run(
            AbilityId ability,
            Player user,
            IEnumerable<GameCardId> cards,
            IEnumerable<GameCharacterId> characters,
            Player? targetPlayer,
            AbilityId? reasonAbility,
            Player? reasonPlayer)
        {
            _ = (ability, user, targetPlayer, reasonAbility, reasonPlayer);
            this.Runs++;
            this.Cards = cards.ToList();
            this.Characters = characters.ToList();
            return Task.FromResult(result);
        }
    }
}
