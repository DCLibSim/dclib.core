namespace DCLib.Effects.LuaHost.UnitTests.CostReductionScenarios;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

/// <summary>
/// The shared set-up for the DarknessBagramon (EX10-059) / Yuu Amano (BT10-093) / Kiriha Aonuma (BT10-088) scenarios.
/// Scripts are the real .lua files in TestScripts; nothing here knows how an ability is registered.
/// <para>
/// To change how the scenarios are wired, edit only the regions marked EDIT HERE:
/// the card facts (names, costs, traits), the script numbers, and <see cref="StartAsync"/> (which scripts are loaded and on which cards).
/// The scenario classes only describe the board (who is where) and what they expect.
/// </para>
/// <para>
/// The player is asked yes/no for every optional ability and answers <see cref="AnswerToOptionalAbilities"/> (default: always refuse).
/// So a card that is still played with every optional ability refused proves that the abilities it needed were mandatory.
/// </para>
/// Requires <c>IGameStateService.GetMemory</c> (added next to <c>SetMemory</c>) and, in the scripts, the proposed cost-reduction API.
/// </summary>
public sealed class DarknessBagramonScenario
{
    // ---- EDIT HERE: card facts ----
    public const string DarknessBagramonNumber = "EX10-059";
    public const string YuuNumber = "BT10-093";
    public const string KirihaNumber = "BT10-088";

    public const int NameDarknessBagramon = 7900;
    public const int NameYuu = 7903;
    public const int NameKiriha = 7904;
    public const int NameBagramon = 7906;
    public const int NameDarkKnightmon = 7907;

    public const int DarknessBagramonCost = 16;

    /// <summary>With memory 0 a cost of 10 can be paid and 11 cannot.</summary>
    public const int MaximumPayableCostAtMemoryZero = 10;

    private static readonly Trait BagraArmy = new(901);

    // ---- end of the card facts ----
    private static readonly Player Turn = new(0);

    private readonly LuaPuzzleMockCreator setup;
    private readonly List<(GameCardId Card, string Number)> scripted = [];
    private readonly Dictionary<Tamer, GameCharacterId> tamers = [];
    private int fillerCount;

    private DarknessBagramonScenario(LuaPuzzleMockCreator setup, GameCardId darknessBagramon)
    {
        this.setup = setup;
        DarknessBagramon = darknessBagramon;
    }

    public enum Tamer
    {
        Yuu,
        Kiriha,
    }

    public GameCardId DarknessBagramon { get; }

    /// <summary>What the player answers when asked whether to use an optional ability.</summary>
    public bool AnswerToOptionalAbilities { get; set; }

    public static DarknessBagramonScenario Create(int memory = 0)
    {
        var setup = LuaPuzzleMockCreator.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        setup.ServiceProvider.GetRequiredService<IGameStateService>().SetMemory(Turn, memory);

        var darknessBagramon = setup.PuzzleHandler.AddCardToLocation(
            Turn,
            new Card
            {
                SetId = DarknessBagramonNumber,
                CardType = CardTypes.Digimon,
                CharacterColour = Colour.Purple,
                CardName = NameDarknessBagramon,
                PlayCost = DarknessBagramonCost,
                Level = 7,
                Dp = 12000,
                Traits = [BagraArmy],
            },
            Location.Hand);
        var scenario = new DarknessBagramonScenario(setup, darknessBagramon);
        scenario.scripted.Add((darknessBagramon, DarknessBagramonNumber));
        return scenario;
    }

    // ---- Board description ----

    /// <summary>Puts Yuu Amano on the field. Cards placed under it are added with <see cref="PutPurpleUnder"/> and the Put...Under methods.</summary>
    public void AddYuu() => AddTamer(Tamer.Yuu, YuuNumber, NameYuu, cost: 3);

    /// <summary>Puts Kiriha Aonuma on the field.</summary>
    public void AddKiriha() => AddTamer(Tamer.Kiriha, KirihaNumber, NameKiriha, cost: 4);

    public void PutBagramonInHand() => setup.PuzzleHandler.AddCardToLocation(Turn, BagramonCard(), Location.Hand);

    public void PutDarkKnightmonInHand() => setup.PuzzleHandler.AddCardToLocation(Turn, DarkKnightmonCard(), Location.Hand);

    public void PutBagramonUnder(Tamer tamer) => AddUnder(tamer, BagramonCard());

    public void PutDarkKnightmonUnder(Tamer tamer) => AddUnder(tamer, DarkKnightmonCard());

    /// <summary>Puts purple Digimon that are neither Bagramon nor DarkKnightmon under the Tamer as digivolution cards.</summary>
    public void PutPurpleUnder(Tamer tamer, int count)
    {
        for (var i = 0; i < count; i++)
        {
            fillerCount++;
            AddUnder(
                tamer,
                new Card { SetId = $"TEST-{fillerCount:000}", CardType = CardTypes.Digimon, CharacterColour = Colour.Purple, CardName = 8000 + fillerCount, PlayCost = 3, Level = 4, Dp = 4000 });
        }
    }

    // ---- EDIT HERE: which scripts are loaded, and on which cards ----

    /// <summary>Loads Initialise.lua and the scripts of every scripted card, then registers each card's abilities.</summary>
    public async Task StartAsync()
    {
        var scripts = new Dictionary<string, string>();
        foreach (var number in scripted.Select(entry => entry.Number).Distinct())
        {
            scripts[number] = await EmbeddedScripts.ReadAsync($"{number}.lua");
        }

        await setup.LuaScriptRuntime.InitialiseAsync(await EmbeddedScripts.ReadAsync("Initialise.lua"), scripts);
        foreach (var (card, number) in scripted)
        {
            await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(card, number);
        }
    }

    // ---- end of the places to edit ----

    /// <summary>Runs the game to the first open game state and reports whether playing DarknessBagramon was offered there.</summary>
    public async Task<bool> IsPlayOfferedAsync() => (await RunAsync(play: false)).Offered;

    /// <summary>Runs the game, plays DarknessBagramon from the first open game state if it is offered, and reports what happened.</summary>
    public Task<ScenarioResult> PlayAsync() => RunAsync(play: true);

    /// <summary>How many times the player was asked a yes/no question (one per optional ability that was not mandatory).</summary>
    public int YesNoQuestionsAsked => setup.MockGameMessageService.ReceivedCalls()
        .Count(call => call.GetMethodInfo().Name == "ChooseYesNo");

    public sealed record ScenarioResult(bool Offered, bool Played, int? MemoryAfterPlay);

    private async Task<ScenarioResult> RunAsync(bool play)
    {
        setup.MockGameMessageService.ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>()).Returns(AnswerToOptionalAbilities);
        // When more cards can be chosen than must be, the first offered are taken. The scenarios only look at how many cards were chosen, not which.
        setup.MockGameMessageService
            .ChooseCard(Arg.Any<Player>(), Arg.Any<IEnumerable<GameCardId>>(), cancellable: Arg.Any<bool>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<GameCardId?>(callInfo.ArgAt<IEnumerable<GameCardId>>(1).First()));
        // When several abilities trigger at once the game asks which goes first. These scenarios do not depend on the order, so the first one goes.
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellable: Arg.Any<bool>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));
        var gameStateService = setup.ServiceProvider.GetRequiredService<IGameStateService>();

        var asked = false;
        var offered = false;
        var played = false;
        int? memoryAfterPlay = null;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                var pass = actions.OfType<PassTurnAction>().First();
                if (played)
                {
                    // The first open game state after the play: read memory before anything else (like passing) changes it.
                    memoryAfterPlay ??= gameStateService.GetMemory(Turn);
                    return pass;
                }

                var playAction = actions.OfType<PlayCardAction>().FirstOrDefault(action => action.GameCardId == DarknessBagramon);
                if (!asked)
                {
                    asked = true;
                    offered = playAction is not null;
                }

                if (play && playAction is not null)
                {
                    played = true;
                    return playAction;
                }

                return pass;
            });

        // The game asks for an open game state after its own set-up steps, so run on until the question this scenario needs was answered.
        for (var i = 0; i < 100 && !(play ? memoryAfterPlay is not null || (asked && !offered) : asked); i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        return new ScenarioResult(offered, played, memoryAfterPlay);
    }

    private void AddTamer(Tamer tamer, string number, int name, short cost)
    {
        var card = setup.PuzzleHandler.AddCardToLocation(
            Turn,
            new Card { SetId = number, CardType = CardTypes.Tamer, CharacterColour = Colour.Purple, CardName = name, PlayCost = cost },
            Location.BattleArea | Location.TopCard);
        tamers[tamer] = setup.PuzzleHandler.CreateCharacterOnField(Turn, card, Location.BattleArea);
        scripted.Add((card, number));
    }

    private void AddUnder(Tamer tamer, Card card) =>
        setup.PuzzleHandler.AddCardToCharacter(card, tamers[tamer], Location.DigivolutionCard);

    private static Card BagramonCard() => new()
    {
        SetId = "TEST-BAG", CardType = CardTypes.Digimon, CharacterColour = Colour.Purple, CardName = NameBagramon, PlayCost = 6, Level = 5, Dp = 6000,
    };

    private static Card DarkKnightmonCard() => new()
    {
        SetId = "TEST-DKM", CardType = CardTypes.Digimon, CharacterColour = Colour.Purple, CardName = NameDarkKnightmon, PlayCost = 6, Level = 5, Dp = 6000,
    };
}
