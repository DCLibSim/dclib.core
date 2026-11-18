namespace DCLib.Effects.LuaHost.UnitTests.KeywordsShould;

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
/// Keywords driven entirely from Lua: a script registers an ability with a keyword and keyword actions (built-in or custom), and asks
/// about them with <c>ability:IsKeyword</c>, <c>ability:HasKeywordAction</c> and <c>Game.GetAbilitiesForHandlerWithKeyword</c>.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-15):
/// <list type="bullet">
/// <item><description><c>Ability.Register</c> takes <c>keyword</c> and <c>keyword_action</c>. An ability is one keyword, so <c>IsKeyword</c> is an
/// exact match. It performs several actions, so <c>HasKeywordAction</c> needs every requested flag.</description></item>
/// <item><description>A custom keyword (<c>CUSTOM_KEYWORD + id</c>) and a custom keyword action bit (<c>CUSTOM_KEYWORD_ACTION &lt;&lt; n</c>) are
/// stored and matched like any other value.</description></item>
/// <item><description>The queries are asked of a handler, a character or a card: <c>Game.GetAbilitiesForHandlerWithKeyword(handler, keyword)</c> and the
/// <c>...KeywordAction</c> version return a plain Lua array (a table) of that handler's matching abilities.</description></item>
/// </list>
/// These are written before the code exists and are expected to fail until it does. How a result is observed: a manual ability is only offered
/// to the player when its <c>condition</c> is true, so each test puts the check in that condition and asks whether the manual ability was offered.
/// ASSUMED (not verified): that a manual ability needs only <c>type</c>, <c>modifier</c>, <c>location</c>, <c>condition</c> and <c>operation</c>;
/// and that <c>Ability.GetHandler(self)</c> returns the character for an ability with the Character modifier. The ability queries return a
/// plain Lua array (not a group), so <c>#</c> and <c>ipairs</c> work on the result. There are no rejection tests: a bad value inside <c>Ability.Register</c> aborts the host
/// (exceptions cannot unwind through a synchronous Lua callback).
/// </remarks>
public sealed class LuaKeywordsShould
{
    private const string CardNumber = "KW-001";

    [Theory]
    [InlineData("KEYWORD_BLOCKER", "keyworded:IsKeyword(KEYWORD_BLOCKER)", true)]
    [InlineData("KEYWORD_BLOCKER", "keyworded:IsKeyword(KEYWORD_RUSH)", false)]
    [InlineData("KEYWORD_BLOCKER", "Ability.IsKeyword(keyworded, KEYWORD_BLOCKER)", true)] // the same call, written without the method form
    [InlineData("CUSTOM_KEYWORD + 3", "keyworded:IsKeyword(CUSTOM_KEYWORD + 3)", true)]
    [InlineData("CUSTOM_KEYWORD + 3", "keyworded:IsKeyword(CUSTOM_KEYWORD + 4)", false)]
    [InlineData("CUSTOM_KEYWORD + 3", "keyworded:IsKeyword(KEYWORD_BLOCKER)", false)] // a custom keyword is not a built-in one
    [InlineData("KEYWORD_BLOCKER", "keyworded:IsKeyword(CUSTOM_KEYWORD + 1)", false)]
    public async Task MatchAnAbilityKeywordExactly(string keyword, string check, bool expected)
    {
        var offered = await Probe(keyworded: $"keyword = {keyword},", check: check);

        Assert.Equal(expected, offered);
    }

    [Theory]
    [InlineData("KEYWORD_ACTION_RECOVER", "keyworded:HasKeywordAction(KEYWORD_ACTION_RECOVER)", true)]
    [InlineData("KEYWORD_ACTION_RECOVER | KEYWORD_ACTION_DRAW", "keyworded:HasKeywordAction(KEYWORD_ACTION_DRAW)", true)]
    [InlineData("KEYWORD_ACTION_RECOVER", "keyworded:HasKeywordAction(KEYWORD_ACTION_RECOVER | KEYWORD_ACTION_DRAW)", false)] // every flag is needed
    [InlineData("KEYWORD_ACTION_RECOVER", "keyworded:HasKeywordAction(KEYWORD_ACTION_DELAY)", false)]
    [InlineData("KEYWORD_ACTION_RECOVER | CUSTOM_KEYWORD_ACTION", "keyworded:HasKeywordAction(CUSTOM_KEYWORD_ACTION)", true)]
    [InlineData("KEYWORD_ACTION_RECOVER | CUSTOM_KEYWORD_ACTION", "keyworded:HasKeywordAction(KEYWORD_ACTION_RECOVER | CUSTOM_KEYWORD_ACTION)", true)]
    [InlineData("KEYWORD_ACTION_RECOVER | CUSTOM_KEYWORD_ACTION", "keyworded:HasKeywordAction(KEYWORD_ACTION_DRAW | CUSTOM_KEYWORD_ACTION)", false)]
    [InlineData("CUSTOM_KEYWORD_ACTION << 2", "keyworded:HasKeywordAction(CUSTOM_KEYWORD_ACTION)", false)] // different custom bits never cross
    [InlineData("CUSTOM_KEYWORD_ACTION << 2", "keyworded:HasKeywordAction(CUSTOM_KEYWORD_ACTION << 2)", true)]
    public async Task MatchKeywordActionsOnlyWhenEveryFlagIsSet(string keywordAction, string check, bool expected)
    {
        var offered = await Probe(keyworded: $"keyword_action = {keywordAction},", check: check);

        Assert.Equal(expected, offered);
    }

    [Theory]
    [InlineData("KEYWORD_BLOCKER", "#Game.GetAbilitiesForHandlerWithKeyword(Ability.GetHandler(self), KEYWORD_BLOCKER) == 1", true)]
    [InlineData("KEYWORD_BLOCKER", "#Game.GetAbilitiesForHandlerWithKeyword(Ability.GetHandler(self), KEYWORD_RUSH) == 0", true)]
    [InlineData("CUSTOM_KEYWORD + 3", "#Game.GetAbilitiesForHandlerWithKeyword(Ability.GetHandler(self), CUSTOM_KEYWORD + 3) == 1", true)]
    [InlineData("CUSTOM_KEYWORD + 3", "#Game.GetAbilitiesForHandlerWithKeyword(Ability.GetHandler(self), CUSTOM_KEYWORD + 4) == 0", true)]
    public async Task ListTheCharactersAbilitiesThatAreAKeyword(string keyword, string check, bool expected)
    {
        // The character has one ability with the given keyword and one with no keyword, so a match is counted once.
        var offered = await Probe(keyworded: $"keyword = {keyword},", check: check);

        Assert.Equal(expected, offered);
    }

    [Theory]
    [InlineData("KEYWORD_ACTION_RECOVER | CUSTOM_KEYWORD_ACTION", "#Game.GetAbilitiesForHandlerWithKeywordAction(Ability.GetHandler(self), KEYWORD_ACTION_RECOVER) == 1")]
    [InlineData("KEYWORD_ACTION_RECOVER | CUSTOM_KEYWORD_ACTION", "#Game.GetAbilitiesForHandlerWithKeywordAction(Ability.GetHandler(self), CUSTOM_KEYWORD_ACTION) == 1")]
    [InlineData("KEYWORD_ACTION_RECOVER | CUSTOM_KEYWORD_ACTION", "#Game.GetAbilitiesForHandlerWithKeywordAction(Ability.GetHandler(self), KEYWORD_ACTION_DRAW) == 0")]
    public async Task ListTheCharactersAbilitiesThatPerformAKeywordAction(string keywordAction, string check)
    {
        var offered = await Probe(keyworded: $"keyword_action = {keywordAction},", check: check);

        Assert.True(offered);
    }

    [Fact]
    public async Task ListTheAbilitiesOfACardAsWellAsOfACharacter()
    {
        // Requirement (agreed 2026-11-18): the query takes any handler. The probe's abilities are registered to the card (and handled by
        // its character), so asking the card finds the keyworded ability just as asking the character does.
        var offered = await Probe(
            keyworded: "keyword = KEYWORD_BLOCKER,",
            check: "#Game.GetAbilitiesForHandlerWithKeyword(card, KEYWORD_BLOCKER) == 1 and #Game.GetAbilitiesForHandlerWithKeyword(Ability.GetHandler(self), KEYWORD_BLOCKER) == 1");

        Assert.True(offered);
    }

    [Fact]
    public async Task ReturnAbilitiesAsAPlainLuaArray()
    {
        // Requirement (agreed 2026-11-18): abilities are rare, so a list of them is a plain table like in YGOPro, not a group. It has
        // no metatable, is indexed from 1, ipairs walks it, and its entries are abilities that can be queried further.
        var offered = await Probe(
            keyworded: "keyword = KEYWORD_BLOCKER,",
            check: """
                (function()
                    local list = Game.GetAbilitiesForHandlerWithKeyword(Ability.GetHandler(self), KEYWORD_BLOCKER)
                    local walked = 0
                    for _, found in ipairs(list) do
                        if not found:IsKeyword(KEYWORD_BLOCKER) then return false end
                        walked = walked + 1
                    end
                    return type(list) == "table" and getmetatable(list) == nil and #list == 1 and walked == 1 and list[1] ~= nil
                end)()
                """);

        Assert.True(offered);
    }

    [Fact]
    public async Task NotMatchAnAbilityWithNoKeyword()
    {
        // An ability registered with no keyword is not any keyword, and the query for it returns nothing.
        var offered = await Probe(keyworded: string.Empty, check: "not keyworded:IsKeyword(KEYWORD_BLOCKER) and #Game.GetAbilitiesForHandlerWithKeyword(Ability.GetHandler(self), KEYWORD_BLOCKER) == 0");

        Assert.True(offered);
    }

    /// <summary>
    /// A card with two abilities: <c>keyworded</c>, an inert triggered ability registered with <paramref name="keyworded"/> (the keyword fields), and a manual ability
    /// whose condition is <paramref name="check"/>. Returns whether the manual ability was offered when the game first opened for the turn player.
    /// </summary>
    private static async Task<bool> Probe(string keyworded, string check)
    {
        var script = $$"""
            local s, id = GetId()
            function s.initial_function(card)
                -- Fail here, with a clear message, if the constants are missing. A nil argument to Ability.IsKeyword would otherwise
                -- throw inside a synchronous Lua callback, which aborts the whole test run.
                assert(KEYWORD_BLOCKER and KEYWORD_RUSH and CUSTOM_KEYWORD and KEYWORD_ACTION_RECOVER and CUSTOM_KEYWORD_ACTION,
                    "TestScripts/Initialise.lua is missing the keyword constants (KEYWORD_*, KEYWORD_ACTION_*, CUSTOM_KEYWORD, CUSTOM_KEYWORD_ACTION).")
                local keyworded = Ability.Register({
                    source = card,
                    handler = card,
                    type = ABILITY_TYPE_TRIGGERED,
                    modifier = ABILITY_MODIFIER_CHARACTER,
                    location = LOCATION_BATTLE_AREA,
                    trigger = TRIGGER_DELETE,
                    {{keyworded}}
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
