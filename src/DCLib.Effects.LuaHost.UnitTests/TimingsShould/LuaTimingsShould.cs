namespace DCLib.Effects.LuaHost.UnitTests.TimingsShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using NSubstitute;
using Xunit;

/// <summary>
/// Timings driven entirely from Lua: a script registers an ability with a timing (built-in or custom), and asks about it with
/// <c>Ability.HasTiming</c> and <c>Game.GetAbilitiesForHandlerWithTiming</c>. A timing is a categorical marker, so the engine never interprets it.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-17):
/// <list type="bullet">
/// <item><description><c>Ability.Register</c> takes <c>timing</c>. An ability has one timing, so <c>HasTiming</c> is an exact match, and a timing
/// of <c>TIMING_NONE</c> (or no timing) never matches.</description></item>
/// <item><description>A custom timing (<c>CUSTOM_TIMING + id</c>) is stored and matched like any other value.</description></item>
/// <item><description><c>Game.GetAbilitiesForHandlerWithTiming(handler, timing)</c> (a character or a card) returns a plain Lua array (a table) of that handler's matching abilities.</description></item>
/// </list>
/// These are written before the code exists and are expected to fail until it does. How a result is observed: a manual ability is only offered
/// to the player when its <c>condition</c> is true, so each test puts the check in that condition and asks whether the manual ability was offered.
/// ASSUMED (not verified): the same as the keyword Lua tests (a manual ability needs only <c>type</c>, <c>modifier</c>, <c>location</c>,
/// <c>condition</c> and <c>operation</c>; <c>Ability.GetHandler(self)</c> returns the character for a Character-modifier ability; the query returns a
/// plain table, so <c>#</c> works on it). The constants <c>TIMING_*</c> and <c>CUSTOM_TIMING</c> must exist in <c>TestScripts/Initialise.lua</c>.
/// </remarks>
public sealed class LuaTimingsShould
{
    private const string CardNumber = "TM-001";

    [Theory]
    [InlineData("TIMING_PLAY", "timed:HasTiming(TIMING_PLAY)", true)]
    [InlineData("TIMING_PLAY", "timed:HasTiming(TIMING_DIGIVOLVE)", false)]
    [InlineData("TIMING_PLAY", "Ability.HasTiming(timed, TIMING_PLAY)", true)] // the same call, written without the method form
    [InlineData("TIMING_PLAY", "timed:HasTiming(TIMING_NONE)", false)] // None is "no timing" and never matches
    [InlineData("CUSTOM_TIMING + 3", "timed:HasTiming(CUSTOM_TIMING + 3)", true)]
    [InlineData("CUSTOM_TIMING + 3", "timed:HasTiming(CUSTOM_TIMING + 4)", false)]
    [InlineData("CUSTOM_TIMING + 3", "timed:HasTiming(TIMING_PLAY)", false)] // a custom timing is not a built-in one
    [InlineData("TIMING_PLAY", "timed:HasTiming(CUSTOM_TIMING + 1)", false)]
    public async Task MatchAnAbilityTimingExactly(string timing, string check, bool expected)
    {
        var offered = await Probe(timed: $"timing = {timing},", check: check);

        Assert.Equal(expected, offered);
    }

    [Theory]
    [InlineData("TIMING_PLAY", "#Game.GetAbilitiesForHandlerWithTiming(Ability.GetHandler(self), TIMING_PLAY) == 1")]
    [InlineData("TIMING_PLAY", "#Game.GetAbilitiesForHandlerWithTiming(Ability.GetHandler(self), TIMING_COUNTER) == 0")]
    [InlineData("CUSTOM_TIMING + 3", "#Game.GetAbilitiesForHandlerWithTiming(Ability.GetHandler(self), CUSTOM_TIMING + 3) == 1")]
    [InlineData("CUSTOM_TIMING + 3", "#Game.GetAbilitiesForHandlerWithTiming(Ability.GetHandler(self), CUSTOM_TIMING + 4) == 0")]
    public async Task ListTheCharactersAbilitiesThatHaveATiming(string timing, string check)
    {
        // The character has one ability with the given timing and one with no timing, so a match is counted once.
        var offered = await Probe(timed: $"timing = {timing},", check: check);

        Assert.True(offered);
    }

    [Fact]
    public async Task NotMatchAnAbilityWithNoTiming()
    {
        // An ability registered with no timing has none of them, and the query for any timing returns nothing for it.
        var offered = await Probe(
            timed: string.Empty,
            check: "not timed:HasTiming(TIMING_PLAY) and not timed:HasTiming(TIMING_NONE) and #Game.GetAbilitiesForHandlerWithTiming(Ability.GetHandler(self), TIMING_PLAY) == 0");

        Assert.True(offered);
    }

    /// <summary>
    /// A card with two abilities: <c>timed</c>, an inert triggered ability registered with <paramref name="timed"/> (the timing field), and a manual ability
    /// whose condition is <paramref name="check"/>. Returns whether the manual ability was offered when the game first opened for the turn player.
    /// </summary>
    private static async Task<bool> Probe(string timed, string check)
    {
        var script = $$"""
            local s, id = GetId()
            function s.initial_function(card)
                -- Fail here, with a clear message, if the constants are missing. A nil argument to Ability.HasTiming would otherwise
                -- throw inside a synchronous Lua callback, which aborts the whole test run.
                assert(TIMING_NONE and TIMING_PLAY and TIMING_DIGIVOLVE and TIMING_COUNTER and CUSTOM_TIMING,
                    "TestScripts/Initialise.lua is missing the timing constants (TIMING_*, CUSTOM_TIMING).")
                local timed = Ability.Register({
                    source = card,
                    handler = card,
                    type = ABILITY_TYPE_TRIGGERED,
                    modifier = ABILITY_MODIFIER_CHARACTER,
                    location = LOCATION_BATTLE_AREA,
                    trigger = TRIGGER_DELETE,
                    {{timed}}
                    operation = function() end
                })
                Ability.Register({
                    source = card,
                    handler = card,
                    type = ABILITY_TYPE_MANUAL,
                    modifier = ABILITY_MODIFIER_CHARACTER,
                    location = LOCATION_BATTLE_AREA,
                    condition = function(self) return {{check}} end,
                    operation = function() end
                })
            end
            """;

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        puzzleHandler.InitializeDuelPuzzle();

        var cardId = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = CardNumber, CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 0, DP = 1000 },
            Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(turnPlayer, cardId, Location.BattleArea);

        await setup.LuaScriptRuntime.InitialiseAsync(
            await EmbeddedScripts.ReadAsync("Initialise.lua"),
            new Dictionary<string, string> { [CardNumber] = script });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(cardId, CardNumber);

        var seen = false;
        var offered = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                seen = true;
                offered = actions.OfType<ManualAbilityAction>().Any();
                return actions.OfType<PassTurnAction>().First();
            });

        // The game asks for an open game state action after its own set-up steps, so play on until it has been asked.
        for (var i = 0; i < 50 && !seen; i++)
        {
            await puzzleHandler.HandleAsync();
        }

        Assert.True(seen, "The game should have opened for the turn player.");
        return offered;
    }
}
