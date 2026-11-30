namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using Abstractions.Services.AbilityService;
using AtomicActions.Memory;
using DCLib.Core.Data.Types;
using DCLib.Core.Data;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.InterruptiveHandler;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using Mocking;
using NSubstitute;
using Xunit;

/// <summary>
/// Scenario 1 (developer, 2026-11-29): ZombiePlutomon BT26-079, cost 12, [Assembly -2: Plutomon].
/// Memory 1 or less: the card is only affordable through Assembly, so Plutomon in Trash is what makes it offered, and Assembly is mandatory.
/// Memory 2 or more: affordable without it, so Plutomon in Trash is optional and so is the ability.
/// The first bullet of the scenario ("If the player has [Plutomon] in Trash, it cannot be offered") was read as "has NO [Plutomon] in Trash".
/// Reductions are logged in the scenario log.
/// </summary>
public class ZombiePlutomonAssemblyShould
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task LowMemory_WithoutPlutomonInTrash_IsNotOffered(int memory)
    {
        var scenario = new Scenario(memory);
        scenario.PutZombiePlutomonInHand(hasPlutomonInTrash: false);

        Assert.False(await scenario.IsPlayOfferedAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task LowMemory_WithPlutomonInTrash_IsOffered(int memory)
    {
        var scenario = new Scenario(memory);
        scenario.PutZombiePlutomonInHand(hasPlutomonInTrash: true);

        Assert.True(await scenario.IsPlayOfferedAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task LowMemory_WithPlutomonInTrash_AssemblyIsMandatoryEvenIfThePlayerRefuses(int memory)
    {
        var scenario = new Scenario(memory);
        scenario.PutZombiePlutomonInHand(hasPlutomonInTrash: true);
        scenario.PlayerAnswersYesToOptionalAbilities(false);

        Assert.True(await scenario.PlayAsync());

        Assert.Equal(["Assembly:2"], scenario.Log);
        Assert.Equal(memory - 10, scenario.MemoryNow);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(2, true)]
    [InlineData(5, false)]
    [InlineData(5, true)]
    public async Task HighMemory_IsOfferedWhetherOrNotPlutomonIsInTrash(int memory, bool plutomonInTrash)
    {
        var scenario = new Scenario(memory);
        scenario.PutZombiePlutomonInHand(plutomonInTrash);

        Assert.True(await scenario.IsPlayOfferedAsync());
    }

    [Fact]
    public async Task HighMemory_WithPlutomonInTrash_AssemblyIsOptional_PlayerRefuses()
    {
        var scenario = new Scenario(2);
        scenario.PutZombiePlutomonInHand(hasPlutomonInTrash: true);
        scenario.PlayerAnswersYesToOptionalAbilities(false);

        Assert.True(await scenario.PlayAsync());

        Assert.Empty(scenario.Log);
        Assert.Equal(-10, scenario.MemoryNow); // Paid the full 12.
    }

    [Fact]
    public async Task HighMemory_WithPlutomonInTrash_AssemblyIsOptional_PlayerAccepts()
    {
        var scenario = new Scenario(2);
        scenario.PutZombiePlutomonInHand(hasPlutomonInTrash: true);
        scenario.PlayerAnswersYesToOptionalAbilities(true);

        Assert.True(await scenario.PlayAsync());

        Assert.Equal(["Assembly:2"], scenario.Log);
        Assert.Equal(-8, scenario.MemoryNow); // Paid 10.
    }

    [Fact]
    public async Task HighMemory_WithoutPlutomonInTrash_IsPlayedForFullCost()
    {
        var scenario = new Scenario(2);
        scenario.PutZombiePlutomonInHand(hasPlutomonInTrash: false);

        Assert.True(await scenario.PlayAsync());

        Assert.Empty(scenario.Log);
        Assert.Equal(-10, scenario.MemoryNow);
    }

    /// <summary>
    /// Harness for the ZombiePlutomon (BT26-079) Assembly scenarios. The Yuu Amano / Kiriha Aonuma / DarknessBagramon scenarios belong in the Lua Host tests.
    /// Everything that depends on how the ability is registered is in <see cref="RegisterAssembly"/>.
    /// <para>
    /// Assumptions (edit if wrong):
    /// <list type="bullet">
    /// <item><description>Memory can be paid while (memory - cost) &gt;= -10 (needs the <c>CanPayCost</c> fix).</description></item>
    /// <item><description><c>IInterruptiveHandler.GetInterruptiveReducePaidCost(EventProperties)</c> sums the Value of every Immediate ability that would be triggered.</description></item>
    /// <item><description>Assembly interrupts at <c>PlayInterrupt</c> and works from Hand or Playing. Assembly -2 reduces the cost by 2 when [Plutomon] is in Trash. The Plutomon card is not moved; the ability is logged.</description></item>
    /// <item><description>"Mandatory" is Optional + <c>MandatoryWhen</c>: mandatory when the cost cannot be paid without it.</description></item>
    /// <item><description>The card's [Main] "reduce by 4 if hand has 5 or fewer cards" is left out; it would make the card always affordable.</description></item>
    /// </list>
    /// </para>
    /// </summary>
    private sealed class Scenario
    {
        private static readonly Player Player0 = new(0);
        private const int ZombiePlutomonName = 7901, PlutomonName = 7902;
        private const int BaseCost = 12;

        private readonly PuzzleHandlerMockCreation setup;
        private readonly List<GameCardId> plutomonInTrash = [];
        private GameCardId playedCard;
        private bool answerYes;
        private bool started;

        public Scenario(int memory)
        {
            setup = PuzzleHandlerMockCreation.Create();
            setup.PuzzleHandler.InitializeDuelPuzzle();
            setup.GetRequiredService<IMemoryService>().SetMemory(Player0, memory);
            setup.MockGameMessageService.ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>()).Returns(_ => answerYes);
        }

        /// <summary>What the abilities did, e.g. "Assembly:2".</summary>
        public List<string> Log { get; } = [];

        public int MemoryNow => setup.GetRequiredService<IGameStateRepository>().GetMemory(Player0);

        /// <summary>The answer for every optional ability the player is asked about. Mandatory abilities are not asked.</summary>
        public void PlayerAnswersYesToOptionalAbilities(bool yes) => answerYes = yes;

        public void PutZombiePlutomonInHand(bool hasPlutomonInTrash)
        {
            playedCard = setup.PuzzleHandler.AddCardToLocation(Player0, Make("BT26-079", ZombiePlutomonName, BaseCost, 5), Location.Hand);
            if (hasPlutomonInTrash)
            {
                plutomonInTrash.Add(setup.PuzzleHandler.AddCardToLocation(Player0, Make("PLUTO-001", PlutomonName, 3, 4), Location.Trash));
            }

            RegisterAssembly();
        }

        private static Card Make(string setId, int name, short cost, int level) => new()
        {
            SetId = setId, CardName = name, Colour = Colour.Purple, CardType = CardTypes.Digimon, PlayCost = cost, Level = level, DP = 1000,
        };

        private int AssemblyReduction() =>
            plutomonInTrash.Any(id => setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(id).HasFlag(Location.Trash)) ? 2 : 0;

        // ---- EDIT HERE: how the Assembly ability is registered ----
        private void RegisterAssembly()
        {
            var abilityService = setup.GetRequiredService<IAbilityService>();
            var handler = setup.GetRequiredService<IInterruptiveHandler>();
            var playEvent = new EventProperties
            {
                TriggerEvent = TriggerEvent.Played,
                TargetCards =
                [
                    playedCard
                ],
                TargetPlayer = Player0,
                EventReason = Reason.None
            };

            var abilityId = abilityService.CreateAbility(playedCard);
            abilityService.SetAbilityType(abilityId, AbilityType.Immediate);
            abilityService.SetAbilityTypeModifier(abilityId, AbilityTypeModifier.Field | AbilityTypeModifier.Optional);
            abilityService.SetLocation(abilityId, Location.Hand | Location.Playing);
            abilityService.SetEvent(abilityId, TriggerEvent.PlayInterrupt);
            abilityService.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => AssemblyReduction() > 0);
            abilityService.SetValue(abilityId, (_, _, _, _, _, _) => AssemblyReduction());
            abilityService.SetMandatoryWhen(abilityId, (_, _, _, _, _, _, _, _) =>
                !setup.GetRequiredService<IGameStateRepository>()
                    .CanPayCost(Player0, (short)(BaseCost - (handler.GetInterruptiveReducePaidCost(playEvent.TriggerEvent) - AssemblyReduction()))));
            abilityService.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
            {
                var amount = AssemblyReduction();
                Log.Add($"Assembly:{amount}");
                handler.ReducePaidCost(TriggerEvent.PlayInterrupt, amount);
                return Task.FromResult(0);
            });
            abilityService.RegisterAbility(abilityId, playedCard);
        }

        public async Task<bool> IsPlayOfferedAsync()
        {
            StartMainPhase();
            var offered = new List<IGameStateAction>();
            setup.MockGameMessageService
                .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
                .Returns<IGameStateAction>(call =>
                {
                    var actions = call.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                    offered.AddRange(actions);
                    return actions.OfType<PassTurnAction>().First();
                });
            await setup.PuzzleHandler.HandleAsync();
            return offered.OfType<PlayCardAction>().Any(a => a.GameCardId == playedCard);
        }

        /// <summary>Plays the card when it is offered, passes otherwise. True when the card is on the field afterwards.</summary>
        public async Task<bool> PlayAsync()
        {
            StartMainPhase();
            var id = playedCard;
            setup.MockGameMessageService
                .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
                .Returns<IGameStateAction>(call =>
                {
                    var actions = call.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                    return actions.OfType<PlayCardAction>().FirstOrDefault(a => a.GameCardId == id) as IGameStateAction
                           ?? actions.OfType<PassTurnAction>().First();
                });
            await setup.PuzzleHandler.HandleAsync();
            return setup.GetRequiredService<IGameCharacterRepository>().GetCharacterFromCard(id) is not null;
        }

        private void StartMainPhase()
        {
            if (started)
            {
                return;
            }

            started = true;
            var gameStateRepository = setup.GetRequiredService<IGameStateRepository>();
            gameStateRepository.AdvanceToPhase(TurnPhase.Main);
            gameStateRepository.IncrementPhaseStep();
        }
    }
}