namespace DCLib.Effects.LuaHost.UnitTests.LabelObjectShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using NSubstitute;
using Xunit;

/// <summary>
/// A label object set from Lua comes back as the same kind of object: an ability, card or character ID (with that kind's methods),
/// or nil.
/// </summary>
/// <remarks>
/// How a result is observed (the same as <c>LuaTimingsShould</c>): a manual ability is only offered to the player when its <c>condition</c>
/// is true, so each test puts the check in that condition and asks whether the manual ability was offered.
/// IDs are userdata without <c>__eq</c>, so a returned ID is checked through a method only its kind has, and the card's DP of 1000.
/// </remarks>
public sealed class LuaLabelObjectShould
{
    private const string CardNumber = "LO-001";

    /// <summary>The probed ability, registered to the card. <c>character</c> is the card's character in the battle area.</summary>
    private const string Probed = "Ability.Register({ source = card, handler = card, type = ABILITY_TYPE_TRIGGERED, trigger = TRIGGER_DELETE, operation = function() end })";

    [Theory]
    [InlineData("probed:SetLabelObject(card)", "probed:GetLabelObject():GetPlayCost() == 0 and probed:GetLabelObject():GetDP() == 1000")]
    [InlineData("probed:SetLabelObject(character)", "probed:GetLabelObject():IsDigimon() and probed:GetLabelObject():GetDP() == 1000")]
    [InlineData("probed:SetLabelObject(probed)", "probed:GetLabelObject():GetHandler():GetDP() == 1000")]
    [InlineData("", "probed:GetLabelObject() == nil")]
    [InlineData("probed:SetLabelObject(card) probed:SetLabelObject(nil)", "probed:GetLabelObject() == nil")]
    [InlineData("probed:SetLabelObject(card) probed:SetLabelObject()", "probed:GetLabelObject() == nil")]
    public async Task ReturnTheObjectItWasSetTo(string setter, string check)
    {
        Assert.True(await Probe(Probed, setter, check));
    }

    [Fact]
    public async Task TakeTheLabelObjectFromTheRegisterTable()
    {
        var offered = await Probe(
            "Ability.Register({ source = card, handler = card, type = ABILITY_TYPE_TRIGGERED, trigger = TRIGGER_DELETE, label_object = character, operation = function() end })",
            string.Empty,
            "probed:GetLabelObject():IsDigimon()");

        Assert.True(offered);
    }

    private static Task<bool> Probe(string create, string setters, string check)
    {
        var script = $$"""
            local s, id = GetId()
            function s.initial_function(card)
                local character = Game.GetMatchingCharacters(function() return true end, 0, LOCATION_BATTLE_AREA, 0)[1]
                assert(character, "The test card's character should be in the battle area.")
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
