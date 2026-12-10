namespace DCLib.Effects.LuaHost.UnitTests.AbilityPropertiesShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using NSubstitute;
using Xunit;

/// <summary>
/// Every ability property can be given in the <c>Ability.Create</c> / <c>Ability.Register</c> table, read back with <c>ability:GetX()</c>,
/// and changed with <c>ability:SetX(value)</c>.
/// </summary>
/// <remarks>
/// How a result is observed (the same as <c>LuaTimingsShould</c>): a manual ability is only offered to the player when its <c>condition</c>
/// is true, so each test puts the check in that condition and asks whether the manual ability was offered.
/// </remarks>
public sealed class LuaAbilityPropertiesShould
{
    private const string CardNumber = "AP-001";

    /// <summary>The fields given to the probed ability by the table tests.</summary>
    private const string AllFields = """
        type = ABILITY_TYPE_TRIGGERED,
        modifier = ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_OPTIONAL,
        location = LOCATION_BATTLE_AREA,
        trigger = TRIGGER_DELETE,
        reset = RESET_END_OF_TURN,
        reset_countdown = 2,
        keyword = KEYWORD_RETALIATION,
        keyword_action = KEYWORD_ACTION_DIGIXROS,
        timing = TIMING_PLAY,
        reason_modifier = REASON_EFFECT | REASON_BATTLE,
        effect_icon = EFFECT_ICON_ONCE_PER_TURN | EFFECT_ICON_HAND,
        properties = ABILITY_PROPERTY_EFFECT,
        description = { set_id = "AP-001", value = 3 },
        count_limit = { count = 2, group = 7, reset = COUNT_RESET_GAME, set_id = "AP-001" },
        targetRange = { LOCATION_HAND, LOCATION_TRASH },
        label = 42,
        """;

    [Theory]
    [InlineData("probed:GetType() == ABILITY_TYPE_TRIGGERED")]
    [InlineData("probed:GetModifier() == ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_OPTIONAL")]
    [InlineData("probed:GetLocation() == LOCATION_BATTLE_AREA")]
    [InlineData("probed:GetTrigger() == TRIGGER_DELETE")]
    [InlineData("probed:GetReset() == RESET_END_OF_TURN")]
    [InlineData("probed:GetResetCountdown() == 2")]
    [InlineData("probed:GetKeyword() == KEYWORD_RETALIATION")]
    [InlineData("probed:GetKeywordAction() == KEYWORD_ACTION_DIGIXROS")]
    [InlineData("probed:GetTiming() == TIMING_PLAY")]
    [InlineData("probed:GetReasonModifier() == REASON_EFFECT | REASON_BATTLE")]
    [InlineData("probed:GetEffectIcon() == EFFECT_ICON_ONCE_PER_TURN | EFFECT_ICON_HAND")]
    [InlineData("probed:GetProperties() == ABILITY_PROPERTY_EFFECT")]
    [InlineData("probed:GetDescription().set_id == 'AP-001' and probed:GetDescription().value == 3")]
    [InlineData("probed:GetCountLimit().count == 2 and probed:GetCountLimit().group == 7 and probed:GetCountLimit().reset == COUNT_RESET_GAME and probed:GetCountLimit().set_id == 'AP-001'")]
    [InlineData("probed:GetTargetRange()[1] == LOCATION_HAND and probed:GetTargetRange()[2] == LOCATION_TRASH")]
    [InlineData("probed:GetLabel() == 42")]
    [InlineData("probed:GetSource():GetDP() == 1000")] // ids are userdata without __eq, so compare through a property of the card
    [InlineData("probed:GetOriginalSource():GetDP() == 1000")]
    public async Task ReadBackEveryFieldGivenToRegister(string check)
    {
        var offered = await Probe(create: $"Ability.Register({{ source = card, handler = card, {AllFields} operation = function() end }})", setters: string.Empty, check: check);

        Assert.True(offered);
    }

    [Theory]
    [InlineData("probed:GetType() == ABILITY_TYPE_TRIGGERED")]
    [InlineData("probed:GetEffectIcon() == EFFECT_ICON_ONCE_PER_TURN | EFFECT_ICON_HAND")]
    [InlineData("probed:GetCountLimit().count == 2")]
    [InlineData("probed:GetLabel() == 42")]
    public async Task ReadBackFieldsGivenToCreateWithoutRegistering(string check)
    {
        var offered = await Probe(create: $"Ability.Create({{ source = card, {AllFields} operation = function() end }})", setters: string.Empty, check: check);

        Assert.True(offered);
    }

    [Fact]
    public async Task UseDefaultsForAnAbilityWithNoOptionalFields()
    {
        var offered = await Probe(
            create: "Ability.Create({ source = card, type = ABILITY_TYPE_TRIGGERED })",
            setters: string.Empty,
            check: "probed:GetCountLimit() == nil and probed:GetDescription() == nil and probed:GetLabel() == 0 "
                + "and probed:GetEffectIcon() == EFFECT_ICON_NONE and probed:GetTiming() == TIMING_NONE and probed:GetReset() == 0 "
                + "and probed:GetLocation() == LOCATION_ALLZONES");

        Assert.True(offered);
    }

    [Fact]
    public async Task DefaultTheOptionalCountLimitFields()
    {
        var offered = await Probe(
            create: "Ability.Create({ source = card, type = ABILITY_TYPE_TRIGGERED, count_limit = { count = 1 } })",
            setters: string.Empty,
            check: "probed:GetCountLimit().count == 1 and probed:GetCountLimit().group == 0 "
                + "and probed:GetCountLimit().reset == COUNT_RESET_TURN and probed:GetCountLimit().set_id == nil");

        Assert.True(offered);
    }

    [Theory]
    [InlineData("probed:SetType(ABILITY_TYPE_IMMEDIATE)", "probed:GetType() == ABILITY_TYPE_IMMEDIATE")]
    [InlineData("probed:SetModifier(ABILITY_MODIFIER_FIELD)", "probed:GetModifier() == ABILITY_MODIFIER_FIELD")]
    [InlineData("probed:SetLocation(LOCATION_HAND)", "probed:GetLocation() == LOCATION_HAND")]
    [InlineData("probed:SetEffect(EFFECT_UPDATE_DP)", "probed:GetEffect() == EFFECT_UPDATE_DP")]
    [InlineData("probed:SetTrigger(TRIGGER_TURNEND)", "probed:GetTrigger() == TRIGGER_TURNEND")]
    [InlineData("probed:SetReset(RESET_END_OF_TURN, 3)", "probed:GetReset() == RESET_END_OF_TURN and probed:GetResetCountdown() == 3")]
    [InlineData("probed:SetReset(RESET_END_OF_TURN)", "probed:GetReset() == RESET_END_OF_TURN and probed:GetResetCountdown() == 0")]
    [InlineData("probed:SetKeyword(KEYWORD_JAMMING)", "probed:GetKeyword() == KEYWORD_JAMMING")]
    [InlineData("probed:SetKeywordAction(CUSTOM_KEYWORD_ACTION)", "probed:GetKeywordAction() == CUSTOM_KEYWORD_ACTION")]
    [InlineData("probed:SetTiming(TIMING_COUNTER)", "probed:GetTiming() == TIMING_COUNTER")]
    [InlineData("probed:SetReasonModifier(REASON_DNA_DIGIVOLVE)", "probed:GetReasonModifier() == REASON_DNA_DIGIVOLVE")]
    [InlineData("probed:SetEffectIcon(EFFECT_ICON_SECURITY)", "probed:GetEffectIcon() == EFFECT_ICON_SECURITY")]
    [InlineData("probed:SetProperties(ABILITY_PROPERTY_RULE | ABILITY_PROPERTY_SPECIAL_RULE)", "probed:GetProperties() == ABILITY_PROPERTY_RULE | ABILITY_PROPERTY_SPECIAL_RULE")]
    [InlineData("probed:SetDescription({ set_id = 'XX-002', value = 9 })", "probed:GetDescription().set_id == 'XX-002' and probed:GetDescription().value == 9")]
    [InlineData("probed:SetDescription(nil)", "probed:GetDescription() == nil")]
    [InlineData("probed:SetCountLimit({ count = 3, group = 1 })", "probed:GetCountLimit().count == 3 and probed:GetCountLimit().group == 1")]
    [InlineData("probed:SetCountLimit(nil)", "probed:GetCountLimit() == nil")]
    [InlineData("probed:SetTargetRange({ LOCATION_SECURITY, LOCATION_DECK })", "probed:GetTargetRange()[1] == LOCATION_SECURITY and probed:GetTargetRange()[2] == LOCATION_DECK")]
    [InlineData("probed:SetLabel(-5)", "probed:GetLabel() == -5")]
    [InlineData("Ability.SetLabel(probed, 8)", "Ability.GetLabel(probed) == 8")] // the same calls, written without the method form
    public async Task ChangeAPropertyWithItsSetter(string setter, string check)
    {
        var offered = await Probe(create: $"Ability.Register({{ source = card, handler = card, {AllFields} operation = function() end }})", setters: setter, check: check);

        Assert.True(offered);
    }

    [Fact]
    public async Task ReplaceTheConditionWithItsSetter()
    {
        // The manual ability itself is probed: its table condition is always false, and the setter replaces it with one that is always true.
        var script = """
            local s, id = GetId()
            function s.initial_function(card)
                local manual = Ability.Register({
                    source = card,
                    handler = card,
                    type = ABILITY_TYPE_MANUAL,
                    modifier = ABILITY_MODIFIER_CHARACTER,
                    location = LOCATION_BATTLE_AREA,
                    condition = function() return false end,
                    operation = function() end
                })
                manual:SetCondition(function() return true end)
            end
            """;

        Assert.True(await RunAndCheckManualOffered(script));
    }

    /// <summary>
    /// A card with two abilities: <c>probed</c>, made by <paramref name="create"/> and then changed by <paramref name="setters"/>, and a manual ability
    /// whose condition is <paramref name="check"/>. Returns whether the manual ability was offered when the game first opened for the turn player.
    /// </summary>
    private static Task<bool> Probe(string create, string setters, string check)
    {
        var script = $$"""
            local s, id = GetId()
            function s.initial_function(card)
                -- Fail here, with a clear message, if the constants are missing: a nil argument inside a synchronous Lua callback aborts the test run.
                assert(EFFECT_ICON_NONE and ABILITY_PROPERTY_NONE and COUNT_RESET_TURN,
                    "TestScripts/Constants.lua is missing the ability property constants (EFFECT_ICON_*, ABILITY_PROPERTY_*, COUNT_RESET_*).")
                local probed = {{create}}
                {{setters}}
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

        return RunAndCheckManualOffered(script);
    }

    private static async Task<bool> RunAndCheckManualOffered(string script)
    {
        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        puzzleHandler.InitializeDuelPuzzle();

        var (_, cardId) = puzzleHandler.AddCharacterOnField(turnPlayer, new Card { SetId = CardNumber, CardType = CardTypes.Digimon, CharacterColour = Colour.Red, CardName = 1, PlayCost = 0, Dp = 1000 }, Location.BattleArea);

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
