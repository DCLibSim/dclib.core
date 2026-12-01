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
/// Only the C# primitives are covered: Game.GetMemory, Game.Suspend, Game.GetPreCheckReduction, Card:HasTrait, Card:GetPlayCost, Character:IsSuspended,
/// and the constants ABILITY_MODIFIER_PRECHECK, LOCATION_PLAYING and TRIGGER_PLAYING_RULE.
/// Helpers such as "can the player pay this cost" or "the cards under Tamers" are Lua utility functions (Utility.lua), built on these primitives, and are not C# functions.
/// (Game.ReducePaidCost, the PRECHECK modifier and mandatory_when working together are covered by LuaCostReductionShould.)
/// </summary>
public class LuaCostReductionApiShould
{
    private const string ReducerNumber = "API-001";
    private const int TamerName = 10, DigimonName = 11, PlayedName = 12;
    private static readonly Player Player0 = new(0);
    private static readonly Trait TestTrait = new(901);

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

        Run(setup, """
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
        // The primitive a Lua utility (such as Util.CanPayCost) builds its own affordability check on.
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
    public async Task CardMethods_ReportTraitsAndPlayCost()
    {
        var setup = await ArrangeAsync();

        Run(setup, """
            local played = Game.GetMatchingCards(function(c) return c:IsName(12) end, 0, LOCATION_HAND, 0)[1]
            HAS_TRAIT = played:HasTrait(901)
            LACKS_TRAIT = played:HasTrait(902)
            COST = played:GetPlayCost()
            """);

        Assert.True(GlobalIsTrue(setup, "HAS_TRAIT == true and LACKS_TRAIT == false and COST == 12"));
    }

    [Fact]
    public async Task GetPreCheckReduction_AddsUpThePreCheckAbilitiesForTheEvent_AndCanExcludeOne()
    {
        // Two PRECHECK abilities for the play (2 and 3), one for the play interrupt (4), and one without PRECHECK (not counted).
        var setup = await ArrangeAsync(reducerScript: Reducers());

        Run(setup, """
            local played = Game.GetMatchingCards(function(c) return c:IsName(12) end, 0, LOCATION_HAND, 0)[1]
            PLAYED = Game.GetPreCheckReduction(TRIGGER_PLAYED, played, nil)
            INTERRUPT = Game.GetPreCheckReduction(TRIGGER_PLAYING_RULE, played, nil)
            EXCLUDING = Game.GetPreCheckReduction(TRIGGER_PLAYED, played, FIRST_ABILITY)
            """);

        Assert.True(GlobalIsTrue(setup, "PLAYED == 5 and INTERRUPT == 4 and EXCLUDING == 3"));
    }

    [Fact]
    public async Task AbilityRegister_AcceptsThePreCheckModifierAndMandatoryWhen()
    {
        var setup = await ArrangeAsync(reducerScript: Reducers());

        // Registering in ArrangeAsync would already have thrown if either was rejected, and the abilities exist.
        Run(setup, "REGISTERED = FIRST_ABILITY ~= nil");

        Assert.True(GlobalIsTrue(setup, "REGISTERED"));
    }

    // ---- Set-up ----

    // PRECHECK abilities on the field's Digimon, which the played card does not need to know anything about.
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
            FIRST_ABILITY = register(TRIGGER_PLAYED, 2, ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_PRECHECK)
            register(TRIGGER_PLAYED, 3, ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_OPTIONAL | ABILITY_MODIFIER_PRECHECK)
            register(TRIGGER_PLAYING_RULE, 4, ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_PRECHECK)
            register(TRIGGER_PLAYED, 100, ABILITY_MODIFIER_FIELD) -- Not a pre-check ability.
        end
        """;

    private static async Task<LuaPuzzleMockCreator> ArrangeAsync(int tamerCards = 2, string? reducerScript = null)
    {
        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        puzzleHandler.InitializeDuelPuzzle();

        var tamerCardId = puzzleHandler.AddCardToLocation(Player0, NewCard("API-TAMER", TamerName, CardTypes.Tamer), Location.BattleArea | Location.TopCard);
        var tamer = puzzleHandler.CreateCharacterOnField(Player0, tamerCardId, Location.BattleArea);
        for (var i = 0; i < tamerCards; i++)
        {
            puzzleHandler.AddCardToCharacter(NewCard($"API-UNDER-{i}", 20 + i, CardTypes.Digimon), tamer, Location.DigivolutionCard);
        }

        var digimonCardId = puzzleHandler.AddCardToLocation(Player0, NewCard(ReducerNumber, DigimonName, CardTypes.Digimon), Location.BattleArea | Location.TopCard);
        var digimon = puzzleHandler.CreateCharacterOnField(Player0, digimonCardId, Location.BattleArea);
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

    private static bool GlobalIsTrue(LuaPuzzleMockCreator setup, string expression) =>
        setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!
            .DoString($"return ({expression}) and true or false")[0].Read<bool>();

    private static Card NewCard(string setId, int name, CardTypes type, short cost = 1, Trait[]? traits = null) => new()
    {
        SetId = setId,
        CardType = type,
        Colour = Colour.Purple,
        CardName = name,
        PlayCost = cost,
        Level = type == CardTypes.Tamer ? -1 : 4,
        DP = 1000,
        Traits = [.. traits ?? []],
    };
}