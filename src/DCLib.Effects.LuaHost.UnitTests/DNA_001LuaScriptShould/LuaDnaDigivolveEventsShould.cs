namespace DCLib.Effects.LuaHost.UnitTests.DNA_001LuaScriptShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

/// <summary>
/// Developer requirement (agreed 2026-11-21): in DNA Digivolution both old characters leave the field, but a DNA Digivolution is not a
/// deletion and not a return to the hand, so it must never raise the Deleted or ToHand events. The engine has no event for "a character
/// leaves the field" yet; when one is added, DNA Digivolution must not raise it either, and the same kind of test should be added for it.
///
/// A watcher on the field listens to the events a test names, with the Field modifier, so it hears every such event
/// whatever it is aimed at. The first test is the control: it shows the watcher is offered when one of those events really is raised, so the
/// second test cannot pass just because the watcher never works.
/// A DNA Digivolution is still a Digivolution, so it must raise the Digivolved event (agreed 2026-11-21). The third test watches
/// <c>TRIGGER_DIGIVOLVED</c> and expects exactly one offer. Its reason (REASON_DNA_DIGIVOLVE) is not checked: an ability's condition is not
/// given the event's reason, so there is no way to observe it from a script.
/// Not compiled or run when written.
/// </summary>
public sealed class LuaDnaDigivolveEventsShould
{
    private const string WatcherNumber = "WATCH-001";
    private const string DnaNumber = "DNA-001";

    [Fact]
    public async Task OfferTheWatcherWhenADeleteEventIsRaised()
    {
        var run = await RunAsync(digivolve: false, watched: ["TRIGGER_DELETE", "TRIGGER_TOHAND"]);

        Assert.Equal(1, run.Offers);
    }

    [Fact]
    public async Task NotRaiseDeletedOrToHandWhenBothCharactersMerge()
    {
        var run = await RunAsync(digivolve: true, watched: ["TRIGGER_DELETE", "TRIGGER_TOHAND"]);

        // The merge really happened: the Level 2 watcher and the one new character are all that is left in the Battle Area.
        Assert.Equal(2, run.BattleAreaCharacters);
        Assert.Equal(0, run.Offers);
    }

    [Fact]
    public async Task RaiseDigivolvedOnceWhenBothCharactersMerge()
    {
        var run = await RunAsync(digivolve: true, watched: ["TRIGGER_DIGIVOLVED"]);

        Assert.Equal(2, run.BattleAreaCharacters);
        Assert.Equal(1, run.Offers);
    }

    private record Run(int Offers, int BattleAreaCharacters);

    private static string Watch(string trigger) => $$"""
            Ability.Register({
                source = card, handler = card, desc = 7,
                type = ABILITY_TYPE_TRIGGERED,
                modifier = ABILITY_MODIFIER_OPTIONAL | ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD,
                location = LOCATION_BATTLE_AREA,
                trigger = {{trigger}},
                condition = function() return true end,
                operation = function() end
            })
        """;

    // The watcher's own manual ability raises Deleted, as the control.
    private const string RaiseDelete = """
            Ability.Register({
                source = card, handler = card,
                type = ABILITY_TYPE_MANUAL,
                modifier = ABILITY_MODIFIER_CHARACTER,
                location = LOCATION_BATTLE_AREA,
                operation = function(self, player) Game.RaiseEvent(TRIGGER_DELETE, REASON_EFFECT, nil) end
            })
        """;

    private static async Task<Run> RunAsync(bool digivolve, string[] watched)
    {
        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var player = new Player(0);
        puzzleHandler.InitializeDuelPuzzle();

        Card Digimon(string setId, Colour colour, int level, int name) => new()
        {
            SetId = setId, CardType = CardTypes.Digimon, Colour = colour, Level = level, CardName = name, PlayCost = (short) level, DP = level * 1000,
        };
        GameCharacterId OnField(Card card)
        {
            var cardId = puzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
            return puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
        }

        // A Level 2 watcher that no DNA requirement matches, so it is never one of the merged characters.
        var watcherCard = puzzleHandler.AddCardToLocation(player, Digimon(WatcherNumber, Colour.Red, 2, 9), Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, watcherCard, Location.BattleArea);

        var scripts = new Dictionary<string, string>
        {
            [WatcherNumber] = $$"""
                local s, id = GetId()
                function s.initial_function(card)
                {{string.Join("\n", watched.Select(Watch))}}
                {{(digivolve ? string.Empty : RaiseDelete)}}
                end
                """,
        };
        GameCardId? dnaCard = null;
        if (digivolve)
        {
            OnField(Digimon("BT1-001", Colour.Red, 3, 1));
            OnField(Digimon("BT1-002", Colour.Blue, 3, 2));
            dnaCard = puzzleHandler.AddCardToLocation(player, Digimon(DnaNumber, Colour.Red, 4, 5), Location.Hand);
            scripts[DnaNumber] = await EmbeddedScripts.ReadAsync("DNA-001.lua");
        }

        await setup.LuaScriptRuntime.InitialiseAsync(await EmbeddedScripts.ReadAsync("Initialise.lua"), scripts);
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(watcherCard, WatcherNumber);
        if (dnaCard is { } dnaId)
        {
            await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(dnaId, DnaNumber);
        }

        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellable: Arg.Any<bool>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));

        // An optional triggered ability is offered by asking its controller yes or no. Count the offers and decline them.
        var offers = 0;
        setup.MockGameMessageService
            .ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>())
            .Returns(_ =>
            {
                offers++;
                return Task.FromResult(false);
            });

        // Use the one action (the DNA Procedure, or the watcher's manual ability) once, then pass.
        var used = false;
        var passed = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                IGameStateAction? chosen = used
                    ? null
                    : digivolve
                        ? actions.OfType<ProcedureCardAction>().FirstOrDefault()
                        : actions.OfType<ManualAbilityAction>().FirstOrDefault();
                if (chosen is not null)
                {
                    used = true;
                    return chosen;
                }

                passed = used;
                return actions.OfType<PassTurnAction>().First();
            });

        for (var i = 0; i < 50 && !passed; i++)
        {
            await puzzleHandler.HandleAsync();
        }

        Assert.True(used, "The action under test should have been offered and used.");
        Assert.True(passed, "The game should have returned to an open state after the action was handled.");

        var battleArea = setup.ServiceProvider.GetRequiredService<IGameStateService>()
            .GetMatchingCharacters(player, _ => true, Location.BattleArea, 0, []);
        return new Run(offers, battleArea.Count);
    }
}
