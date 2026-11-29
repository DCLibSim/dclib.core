namespace DCLib.Effects.LuaHost.UnitTests.ScriptPropertiesShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

/// <summary>
/// Custom properties that a card script declares on its own script table, and another script checks. The model is YGOPro's: after
/// <c>function s.initial_function(card) ... end</c> the script declares <c>s.in_text = { "Greymon", "Garurumon" }</c>, then registers its table in the
/// shared main table, <c>CardScripts[id] = s</c>, where <c>id</c> is the card number that <c>GetId()</c> returns. The C# engine never sees any of it, so
/// the shape of a property is whatever the script authors agree on. <c>in_text</c> is the property of a card that mentions [Greymon] in its text.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-27, "follow YGOPro's example", "multiple lua scripts ... declared in the TestScripts", "2 that declare the
/// same property with different values", "Card.GetScript is unnecessary", "registering a table within another table", "check against the main table
/// using the card's ID", "only do the check while we're inside an operation or filter"):
/// <list type="bullet">
/// <item><description><c>TestScripts/SP-001.lua</c> declares <c>s.in_text = { "Greymon", "Garurumon" }</c> and <c>TestScripts/SP-002.lua</c> declares
/// <c>s.in_text = { "Omnimon" }</c>: the same property with different values. Each registers its table in <c>CardScripts</c> under its own card number.</description></item>
/// <item><description><c>TestScripts/SP-003.lua</c> has a manual ability whose operation checks <c>Util.InTextContains(number, name)</c> (in <c>TestScripts/Utility.lua</c>, which SP-003 loads;
/// it reads <c>CardScripts[number].in_text</c>) for six (number, name) pairs, and registers a flag on its card for each pair that matches. The check runs in the operation, never while the scripts load.</description></item>
/// <item><description>Nothing new is needed in the engine: the table is plain Lua, and the only host features used are <c>GetId()</c>, the card dictionary
/// that <c>InitialiseAsync</c> loads, and the flag API. A number that was never registered, or a script that never declared the property, matches nothing
/// and is not an error.</description></item>
/// </list>
/// These are written to pass with the host as it is. The three scripts are test fixtures added at the developer's request, and no existing script, nor
/// <c>Initialise.lua</c>, is changed. Because <c>Initialise.lua</c> is not changed, each fixture creates the main table itself
/// (<c>CardScripts = CardScripts or {}</c>); once the table is agreed, it belongs in <c>Initialise.lua</c>.
/// How a result is observed: the test uses the checker's manual ability once, then reads the flags from the engine, as the Event Hook test does.
/// Which scripts are loaded is what varies: a script is registered when it is in the card dictionary, whether or not a card of that number is on the field.
/// ASSUMED (not verified): that a manual ability needs only <c>type</c>, <c>modifier</c>, <c>location</c> and <c>operation</c> to register and to appear as a
/// <see cref="ManualAbilityAction"/>; that its operation runs when the test chooses that action; and that <c>card:RegisterFlag(group)</c> without a reset is
/// read back by <c>IAbilityService.GetFlag</c> on the card. Not compiled or run here.
/// </remarks>
public sealed class LuaScriptPropertiesShould
{
    private const string Checker = "SP-003";

    // The flag groups of SP-003's checks, in the same order as its CHECKS table.
    private const uint Sp001ListsGreymon = 1;
    private const uint Sp001ListsGarurumon = 2;
    private const uint Sp001ListsOmnimon = 3;
    private const uint Sp002ListsOmnimon = 4;
    private const uint Sp002ListsGreymon = 5;
    private const uint UnregisteredListsGreymon = 6;

    private static readonly uint[] AllGroups =
    [
        Sp001ListsGreymon, Sp001ListsGarurumon, Sp001ListsOmnimon, Sp002ListsOmnimon, Sp002ListsGreymon, UnregisteredListsGreymon,
    ];

    [Fact]
    public async Task SeeTheValuesEachScriptDeclared()
    {
        // Stub guard: SP-001 and SP-002 declare the same property, so a main table that mixes them up (or registers one under the other's number) fails here.
        var matches = await Probe("SP-001", "SP-002");

        Assert.Equal([Sp001ListsGreymon, Sp001ListsGarurumon, Sp002ListsOmnimon], matches);
    }

    [Fact]
    public async Task SeeOnlyTheScriptsThatAreLoaded()
    {
        // SP-001 alone: the Omnimon of SP-002 is not there to be found.
        var matches = await Probe("SP-001");

        Assert.Equal([Sp001ListsGreymon, Sp001ListsGarurumon], matches);
    }

    [Fact]
    public async Task SeeTheOtherScriptWhenItIsTheOnlyOneLoaded()
    {
        var matches = await Probe("SP-002");

        Assert.Equal([Sp002ListsOmnimon], matches);
    }

    [Fact]
    public async Task MatchNothingWhenNoScriptDeclaredTheProperty()
    {
        // Only the checker, which never declared in_text and which never created the main table: the check must not throw, and finds nothing.
        var matches = await Probe();

        Assert.Empty(matches);
    }

    [Fact]
    public async Task SeeTheSameValuesWhicheverOrderTheScriptsLoadIn()
    {
        // The check runs in the operation, after every script has loaded, so the order of the card dictionary makes no difference.
        var forwards = await Probe("SP-001", "SP-002");
        var backwards = await Probe("SP-002", "SP-001");

        Assert.Equal(forwards, backwards);
    }

    /// <summary>
    /// Puts the checker (SP-003) on the field, loads the checker and the scripts of <paramref name="loaded"/> from TestScripts in that order, uses the
    /// checker's manual ability once, plays on until the game is open again, and returns the flag groups that are registered on the checker's card.
    /// </summary>
    private static async Task<IReadOnlyList<uint>> Probe(params string[] loaded)
    {
        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        puzzleHandler.InitializeDuelPuzzle();

        var checkerCard = puzzleHandler.AddCardToLocation(
            turnPlayer,
            new Card { SetId = Checker, CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 0, DP = 1000 },
            Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(turnPlayer, checkerCard, Location.BattleArea);

        var scripts = new Dictionary<string, string>();
        foreach (var number in loaded.Append(Checker))
        {
            scripts[number] = await EmbeddedScripts.ReadAsync($"{number}.lua");
        }

        await setup.LuaScriptRuntime.InitialiseAsync(await EmbeddedScripts.ReadAsync("Initialise.lua"), scripts);
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(checkerCard, Checker);

        // Use the manual ability once, then pass. Passing means the operation has finished and the game is open again.
        var used = false;
        var passed = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                var manual = used ? null : actions.OfType<ManualAbilityAction>().FirstOrDefault();
                if (manual is not null)
                {
                    used = true;
                    return manual;
                }

                passed = used;
                return actions.OfType<PassTurnAction>().First();
            });

        // Any ability prompt is answered with the first option.
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellable: Arg.Any<bool>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));

        for (var i = 0; i < 50 && !passed; i++)
        {
            await puzzleHandler.HandleAsync();
        }

        Assert.True(used, "The checker's manual ability should have been offered and used.");
        Assert.True(passed, "The game should have returned to an open state after the operation finished.");

        var abilityService = setup.ServiceProvider.GetRequiredService<IAbilityService>();
        return AllGroups.Where(group => abilityService.GetFlag(checkerCard, group) > 0).ToList();
    }
}
