namespace DCLib.Effects.LuaHost.UnitTests.CostReductionShould;

using Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using Xunit;

/// <summary>
/// Interpreter tests (developer, 2026-12-01): these check that the functions and abilities scripts need for cost-reducing effects such as
/// Yuu Amano, Kiriha Aonuma and DigiXros are available in Lua and do what they say. They are not tests of any card's rules, which belong to the scripts.
/// Each function is called directly from a script. Uses only the Lua API and the public puzzle set-up.
/// Only the C# primitives are covered: Game.CanPayCost, Game.GetMemory, Game.GetReducedPaidCost, Game.ReducePaidCost, Game.Suspend, Ability:GetHandlerPlayer, Card:IsTrait (built on the public service's GetTraits; any of the traits matches), Card:GetLevel, Card:GetPlayCost, Character:IsSuspended, Card:HasDigiXros (written in Lua over the DigiXros effect keyword),
/// and the constants ABILITY_MODIFIER_PRECHECK, LOCATION_PLAYING and TRIGGER_PLAYING_RULE.
/// Helpers such as "the cards under Tamers" are Lua utility functions (Utility.lua), built on these primitives, and are not C# functions.
/// (The PRECHECK modifier, mandatory_when and the paid cost reductions working together are covered by the scenario tests.)
/// </summary>
public class LuaCostReductionApiShould
{
    private const string ReducerNumber = "API-001";
    private const int TamerName = 10, DigimonName = 11, PlayedName = 12;
    private static readonly Player Player0 = new(0);
    // The trait the played card has, and one it does not have. Scripts get them as named constants, never as bare numbers.
    private const ushort TestTraitNumber = 901, OtherTraitNumber = 902, UnusedTraitNumber = 903;
    private static readonly Trait TestTrait = new(TestTraitNumber);

    [Fact]
    public async Task TheConstantsExist()
    {
        var setup = await ArrangeAsync();

        Assert.True(GlobalIsTrue(
            setup,
            "ABILITY_MODIFIER_PRECHECK == 0x100 and LOCATION_PLAYING ~= nil and TRIGGER_PLAYING_RULE ~= nil and TRIGGER_PLAYING_RULE ~= TRIGGER_PLAYED"));
    }

    [Fact]
    public async Task Suspend_SuspendsTheCharacterOnce()
    {
        var setup = await ArrangeAsync();

        // Game.Suspend is async, so the script has to be started the way the engine starts one.
        await RunAsync(setup, """
            local tamer = Game.GetMatchingCharacters(function(c) return c:IsName(10) end, 0, LOCATION_BATTLE_AREA, 0)[1]
            BEFORE = tamer:IsSuspended()
            FIRST = Game.Suspend(tamer)
            AFTER = tamer:IsSuspended()
            SECOND = Game.Suspend(tamer)
            """);

        Assert.True(GlobalIsTrue(setup, "BEFORE == false and FIRST == true and AFTER == true and SECOND == false"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-4)]
    public async Task GetMemory_ReturnsThePlayersMemory(int memory)
    {
        // The primitive for scripts that need the memory itself; whether a cost can be paid is Game.CanPayCost.
        var setup = await ArrangeAsync();
        var gameStateService = setup.ServiceProvider.GetRequiredService<IGameStateService>();
        gameStateService.SetMemory(Player0, memory);

        Run(setup, "MEMORY = Game.GetMemory(0)");

        Assert.True(GlobalIsTrue(setup, $"MEMORY == {memory}"));
    }

    [Fact]
    public async Task CharacterGetDigivolutionCards_CanBeCombinedWithMatchingCharactersToFindCardsUnderTamers()
    {
        // The existing primitives a Lua utility uses to find the cards under Tamers: the Tamer has 2 digivolution cards, the Digimon has 1.
        var setup = await ArrangeAsync();

        Run(setup, """
            local tamer = Game.GetMatchingCharacters(function(c) return c:IsName(10) end, 0, LOCATION_BATTLE_AREA, 0)[1]
            local digimon = Game.GetMatchingCharacters(function(c) return c:IsName(11) end, 0, LOCATION_BATTLE_AREA, 0)[1]
            TAMER_COUNT = tamer:GetDigivolutionCards():GetCount()
            DIGIMON_COUNT = digimon:GetDigivolutionCards():GetCount()
            """);

        Assert.True(GlobalIsTrue(setup, "TAMER_COUNT == 2 and DIGIMON_COUNT == 1"));
    }

    [Fact]
    public async Task CharacterIsTamer_FollowsTheEnginesTamerCheck()
    {
        var setup = await ArrangeAsync();

        Run(setup, """
            local tamer = Game.GetMatchingCharacters(function(c) return c:IsName(10) end, 0, LOCATION_BATTLE_AREA, 0)[1]
            local digimon = Game.GetMatchingCharacters(function(c) return c:IsName(11) end, 0, LOCATION_BATTLE_AREA, 0)[1]
            TAMER = tamer:IsTamer()
            DIGIMON = digimon:IsTamer()
            """);

        Assert.True(GlobalIsTrue(setup, "TAMER == true and DIGIMON == false"));
    }

    [Fact]
    public async Task CharacterAddToDigivolutionCard_PutsTheCardUnderTheCharacter()
    {
        var setup = await ArrangeAsync();

        Run(setup, """
            local tamer = Game.GetMatchingCharacters(function(c) return c:IsName(10) end, 0, LOCATION_BATTLE_AREA, 0)[1]
            local played = Game.GetMatchingCards(function(c) return c:IsName(12) end, 0, LOCATION_HAND, 0)[1]
            BEFORE = tamer:GetDigivolutionCards():GetCount()
            ADDED = tamer:AddToDigivolutionCard(played)
            AFTER = tamer:GetDigivolutionCards():GetCount()
            """);

        Assert.True(GlobalIsTrue(setup, "BEFORE == 2 and ADDED == true and AFTER == 3"));
    }

    [Theory]
    [InlineData(0, 10, true)]
    [InlineData(0, 11, false)]
    [InlineData(5, 15, true)]
    [InlineData(-4, 7, false)]
    public async Task CanPayCost_FollowsTheEnginesMemoryRule(int memory, int cost, bool expected)
    {
        // The engine's own rule, asked through the interpreter: paying must not take memory below -10.
        var setup = await ArrangeAsync();
        setup.ServiceProvider.GetRequiredService<IGameStateService>().SetMemory(Player0, memory);

        Run(setup, $"CAN = Game.CanPayCost(0, {cost})");

        Assert.True(GlobalIsTrue(setup, $"CAN == {expected.ToString().ToLowerInvariant()}"));
    }

    [Fact]
    public async Task UtilAddDigivolutionCards_PutsEveryCardOfTheGroupUnderTheCharacter()
    {
        var setup = await ArrangeAsync();

        Run(setup, """
            local tamer = Game.GetMatchingCharacters(function(c) return c:IsName(10) end, 0, LOCATION_BATTLE_AREA, 0)[1]
            local played = Game.GetMatchingCards(function(c) return c:IsName(12) end, 0, LOCATION_HAND, 0)
            Util.AddDigivolutionCards(tamer, played)
            AFTER = tamer:GetDigivolutionCards():GetCount()
            """);

        Assert.True(GlobalIsTrue(setup, "AFTER == 3"));
    }

    [Fact]
    public async Task CardMethods_ReportLevelAndPlayCost()
    {
        var setup = await ArrangeAsync();

        Run(setup, """
            local played = Game.GetMatchingCards(function(c) return c:IsName(12) end, 0, LOCATION_HAND, 0)[1]
            COST = played:GetPlayCost()
            LEVEL = played:GetLevel()
            """);

        Assert.True(GlobalIsTrue(setup, "COST == 12 and LEVEL == 4"));
    }

    [Fact]
    public async Task IsTrait_MatchesWhenAnyOfTheTraitsMatches()
    {
        var setup = await ArrangeAsync();

        Run(setup, $"""
            local TRAIT_TEST = {TestTraitNumber}
            local TRAIT_OTHER = {OtherTraitNumber}
            local TRAIT_UNUSED = {UnusedTraitNumber}
            local played = Game.GetMatchingCards(function(c) return c:IsName(12) end, 0, LOCATION_HAND, 0)[1]
            ONE_MATCHING = played:IsTrait(TRAIT_TEST)
            ONE_NOT_MATCHING = played:IsTrait(TRAIT_OTHER)
            ANY_MATCHING = played:IsTrait(TRAIT_OTHER, TRAIT_UNUSED, TRAIT_TEST)
            NONE_MATCHING = played:IsTrait(TRAIT_OTHER, TRAIT_UNUSED)
            """);

        Assert.True(GlobalIsTrue(setup, "ONE_MATCHING == true and ONE_NOT_MATCHING == false and ANY_MATCHING == true and NONE_MATCHING == false"));
    }

    [Fact]
    public async Task AbilityRegister_AcceptsThePreCheckModifierAndMandatoryWhen()
    {
        var setup = await ArrangeAsync(reducerScript: Reducers());

        // Registering in ArrangeAsync would already have thrown if either was rejected, and the abilities exist.
        Run(setup, "REGISTERED = FIRST_ABILITY ~= nil");

        Assert.True(GlobalIsTrue(setup, "REGISTERED"));
    }

    [Fact]
    public async Task ReducedPaidCost_IsZeroAndCannotBeReducedWhenNoPlayWindowIsOpen()
    {
        // The reductions themselves happen inside a play's interrupt windows, which the scenario tests drive.
        var setup = await ArrangeAsync();

        Run(setup, """
            REDUCED = Game.GetReducedPaidCost(TRIGGER_PLAYED)
            RESULT = Game.ReducePaidCost(TRIGGER_PLAYED, 3)
            """);

        Assert.True(GlobalIsTrue(setup, "REDUCED == 0 and RESULT == false"));
    }

    [Fact]
    public async Task HasDigiXros_IsTrueForACardWhoseAbilityPerformsTheDigiXrosKeyword()
    {
        var setup = await ArrangeAsync(reducerScript: DigiXrosKeywordScript());

        Run(setup, """
            HOLDER_HAS_DIGIXROS = HOLDER:HasDigiXros()
            local played = Game.GetMatchingCards(function(c) return c:IsName(12) end, 0, LOCATION_HAND, 0)[1]
            PLAYED_HAS_DIGIXROS = played:HasDigiXros()
            """);

        Assert.True(GlobalIsTrue(setup, "HOLDER_HAS_DIGIXROS == true and PLAYED_HAS_DIGIXROS == false"));
    }

    [Fact]
    public async Task AbilityGetHandlerPlayer_ReturnsThePlayerThatControlsTheHandler()
    {
        var setup = await ArrangeAsync(reducerScript: DigiXrosKeywordScript());

        Run(setup, """
            local ability = Game.GetAbilitiesWithKeywordAction(HOLDER, KEYWORD_ACTION_DIGIXROS)[1]
            HANDLER_PLAYER = ability:GetHandlerPlayer()
            """);

        Assert.True(GlobalIsTrue(setup, "HANDLER_PLAYER == 0"));
    }

    [Fact]
    public async Task HasDigiXros_IsFalseWhenNoAbilityPerformsTheDigiXrosKeyword()
    {
        var setup = await ArrangeAsync(reducerScript: Reducers());

        Run(setup, "HAS = HOLDER:HasDigiXros()");

        Assert.True(GlobalIsTrue(setup, "HAS == false"));
    }

    // ---- Set-up ----

    // PRECHECK abilities on the field's Digimon, which the played card does not need to know anything about.
    // An ability handled by a card on the field needs ABILITY_MODIFIER_CHARACTER, or the card's location never matches LOCATION_BATTLE_AREA,
    // and ABILITY_MODIFIER_FIELD, or it only triggers for events that target its own character.
    private static string Reducers() => """
        local s, id = GetId()
        local function register(trigger, value, modifier)
            return Ability.Register({
                source = s.card,
                handler = s.card,
                type = ABILITY_TYPE_IMMEDIATE,
                modifier = modifier,
                location = LOCATION_BATTLE_AREA,
                trigger = trigger,
                value = function() return value end,
                mandatory_when = function() return false end,
                operation = function() end
            })
        end
        function s.initial_function(card)
            s.card = card
            HOLDER = card
            FIRST_ABILITY = register(TRIGGER_PLAYED, 2, ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_PRECHECK)
            register(TRIGGER_PLAYED, 3, ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_OPTIONAL | ABILITY_MODIFIER_PRECHECK)
            register(TRIGGER_PLAYING_RULE, 4, ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_PRECHECK)
            register(TRIGGER_PLAYED, 100, ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD) -- Not a pre-check ability.
        end
        """;

    // One ability that performs the DigiXros keyword (what DigiXros.Register sets up), and one ordinary ability that does not.
    private static string DigiXrosKeywordScript() => """
        local s, id = GetId()
        function s.initial_function(card)
            HOLDER = card
            Ability.Register({
                source = card,
                handler = card,
                type = ABILITY_TYPE_IMMEDIATE,
                modifier = ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_PRECHECK,
                location = LOCATION_BATTLE_AREA,
                trigger = TRIGGER_PLAYING_RULE,
                keyword_action = KEYWORD_ACTION_DIGIXROS,
                value = function() return 1 end,
                operation = function() end
            })
            Ability.Register({
                source = card,
                handler = card,
                type = ABILITY_TYPE_IMMEDIATE,
                modifier = ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD,
                location = LOCATION_BATTLE_AREA,
                trigger = TRIGGER_PLAYED,
                operation = function() end
            })
        end
        """;

    private static async Task<LuaPuzzleMockCreator> ArrangeAsync(int tamerCards = 2, string? reducerScript = null)
    {
        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        puzzleHandler.InitializeDuelPuzzle();

        var (tamer, _) = puzzleHandler.AddCharacterOnField(Player0, NewCard("API-TAMER", TamerName, CardTypes.Tamer), Location.BattleArea);
        for (var i = 0; i < tamerCards; i++)
        {
            puzzleHandler.AddCardToCharacter(NewCard($"API-UNDER-{i}", 20 + i, CardTypes.Digimon), tamer, Location.DigivolutionCard);
        }

        var (digimon, digimonCardId) = puzzleHandler.AddCharacterOnField(Player0, NewCard(ReducerNumber, DigimonName, CardTypes.Digimon), Location.BattleArea);
        puzzleHandler.AddCardToCharacter(NewCard("API-DIGI-UNDER", 30, CardTypes.Digimon), digimon, Location.DigivolutionCard);

        puzzleHandler.AddCardToLocation(
            Player0,
            NewCard("API-PLAYED", PlayedName, CardTypes.Digimon, cost: 12, traits: [TestTrait]),
            Location.Hand);

        await setup.LuaScriptRuntime.InitialiseAsync(
            await EmbeddedScripts.ReadAsync("Initialise.lua"),
            new Dictionary<string, string> { [ReducerNumber] = reducerScript ?? "local s, id = GetId()\nfunction s.initial_function(card) end" });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(digimonCardId, ReducerNumber);
        return setup;
    }

    private static void Run(LuaPuzzleMockCreator setup, string script) =>
        setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!.DoString(script);

    private static async Task RunAsync(LuaPuzzleMockCreator setup, string script) =>
        await LuaScriptRunner.RunAsync(setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!, script, CancellationToken.None);

    private static bool GlobalIsTrue(LuaPuzzleMockCreator setup, string expression) =>
        setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!
            .DoString($"return ({expression}) and true or false")[0].Read<bool>();

    private static Card NewCard(string setId, int name, CardTypes type, short cost = 1, Trait[]? traits = null) => new()
    {
        SetId = setId,
        CardType = type,
        CharacterColour = Colour.Purple,
        CardName = name,
        PlayCost = cost,
        Level = type == CardTypes.Tamer ? -1 : 4,
        Dp = 1000,
        Traits = [.. traits ?? []],
    };
}