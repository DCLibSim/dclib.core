namespace DCLib.Effects.LuaHost.UnitTests.CustomValuesShould;

using Core.Rules.Abstractions.Types;
using Core.Rules.Abstractions.Services.GameHandlerService;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using Exceptions;
using Helpers;
using NSubstitute;
using Xunit;

/// <summary>
/// Behaviour of custom trigger events driven entirely from Lua: one card's manual ability raises a custom event, and other cards'
/// triggered abilities react to it, or don't.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-13, "test behaviour"):
/// <list type="bullet">
/// <item><description>A script registers a triggered ability with <c>trigger = CUSTOM_TRIGGER + id</c>, and another ability raises that event with
/// <c>Game.RaiseEvent(trigger, reason, targetCards, targetCharacters, targetPlayer, reasonAbility, reasonPlayer)</c>. The ability reacts, and is offered to its controller because it is optional.</description></item>
/// <item><description>"Trigger only for this card specifically": an event aimed at a card triggers abilities on that card, and not on others,
/// unless the other ability has the Field modifier.</description></item>
/// <item><description>An event raised with no target triggers only Field abilities.</description></item>
/// <item><description>A different custom id never reacts.</description></item>
/// <item><description>A trigger that is not a number is rejected when it is passed in.</description></item>
/// </list>
/// Agreed 2026-11-19: a trigger event is a plain integer id, not a set of flags. NuLua stores every Lua number as a double, which holds a whole number
/// below 2^53 exactly, so a script passes <c>CUSTOM_TRIGGER + id</c> (<c>CUSTOM_TRIGGER</c> is 16777216) and the host reads it as a <see cref="TriggerEvent"/>
/// through the ordinary int converter, like every other id. An ability has one event, so a script that wants two registers the ability twice.
/// Any event, built-in or custom, can be raised. A rejected <c>Ability.Register</c> trigger is not tested here, because that function is a synchronous
/// callback, where the same error would abort the process; the same reader is tested through <c>Game.RaiseEvent</c> instead.
/// Known gap: the int converter does not range-check, so a number that is not an id (for example a negative one) is not rejected on the Lua side.
/// The engine rejects an undefined event when an ability is registered with it; the skipped test below records the gap.
/// ASSUMED (not verified): that a manual ability only needs <c>type</c>, <c>location</c> and <c>operation</c> to register and to appear as a
/// <see cref="ManualAbilityAction"/>; that the engine asks <c>ChooseYesNo</c> when an optional triggered ability is offered, as in the Tai tests;
/// and that a card on the field can aim an event at itself by passing <c>card</c> as the target card.
/// </remarks>
public sealed class LuaCustomEventsShould
{
    private const string RaiserNumber = "CT-001";
    private const string BystanderNumber = "CT-002";
    private const string Watched = "CUSTOM_TRIGGER + 42";
    private const string OtherId = "CUSTOM_TRIGGER + 43";

    [Fact]
    public async Task OfferAnAbilityWhoseCardTheEventIsAimedAt()
    {
        // The raiser card both raises event 42 at itself and watches for 42. Aimed at its own card, so its watcher reacts.
        var offers = await Run(
            raiser: Raise(Watched, aim: "card") + Watch(Watched, field: false),
            bystander: null);

        Assert.Equal(1, offers);
    }

    [Fact]
    public async Task NotOfferAnAbilityOnAnotherCardTheEventIsNotAimedAt()
    {
        // "Trigger this event only for this card specifically." The bystander watches 42, but the event is aimed at the raiser.
        var offers = await Run(
            raiser: Raise(Watched, aim: "card"),
            bystander: Watch(Watched, field: false));

        Assert.Equal(0, offers);
    }

    [Fact]
    public async Task OfferAFieldAbilityOnAnotherCardWhateverTheEventIsAimedAt()
    {
        var offers = await Run(
            raiser: Raise(Watched, aim: "card"),
            bystander: Watch(Watched, field: true));

        Assert.Equal(1, offers);
    }

    [Fact]
    public async Task NotOfferANonFieldAbilityWhenTheEventHasNoTarget()
    {
        var offers = await Run(
            raiser: Raise(Watched, aim: "nil") + Watch(Watched, field: false),
            bystander: null);

        Assert.Equal(0, offers);
    }

    [Fact]
    public async Task OfferAFieldAbilityWhenTheEventHasNoTarget()
    {
        var offers = await Run(
            raiser: Raise(Watched, aim: "nil") + Watch(Watched, field: true),
            bystander: null);

        Assert.Equal(1, offers);
    }

    [Fact]
    public async Task NotOfferAnAbilityForADifferentCustomId()
    {
        var offers = await Run(
            raiser: Raise(OtherId, aim: "card") + Watch(Watched, field: true),
            bystander: null);

        Assert.Equal(0, offers);
    }

    [Fact]
    public async Task NotMistakeACustomIdForABuiltInEvent()
    {
        // 0x4 is TRIGGER_DELETE. A custom value that contains it must not wake an ability on the built-in event.
        var offers = await Run(
            raiser: Raise("CUSTOM_TRIGGER + TRIGGER_DELETE", aim: "card") + Watch("TRIGGER_DELETE", field: true),
            bystander: null);

        Assert.Equal(0, offers);
    }

    [Fact]
    public async Task NotRejectAValidRaisedTrigger()
    {
        // Control for the theory below: the same call with a valid value must not throw.
        var offers = await Run(raiser: Raise(Watched, aim: "card"), bystander: null);

        Assert.Equal(0, offers);
    }

    [Theory]
    [InlineData("'delete'")] // not a number
    [InlineData("true")]
    public async Task RejectARaisedTriggerThatIsNotANumber(string trigger)
    {
        // Game.RaiseEvent is an async function, so its argument errors come back as ordinary exceptions. (Ability.Register is a synchronous
        // callback, where the same error would abort the process, so the rejection is tested here instead.)
        await Assert.ThrowsAnyAsync<InvalidLuaDataTypeException<int>>(() => Run(raiser: Raise(trigger, aim: "card"), bystander: null));
    }

    [Theory(Skip = "Known gap: the int converter does not range-check, so these reach the engine unchanged. Re-enable if a range check is added.")]
    [InlineData("2.0^70")] // far outside the range
    [InlineData("-1")] // negative
    public async Task RejectARaisedTriggerThatIsNotAnId(string trigger)
    {
        await Assert.ThrowsAnyAsync<Exception>(() => Run(raiser: Raise(trigger, aim: "card"), bystander: null));
    }

    /// <summary>A manual ability on the card that raises <paramref name="trigger"/> aimed at the card itself ("card") or at nothing ("nil").</summary>
    private static string Raise(string trigger, string aim) => $$"""
            Ability.Register({
                source = card,
                handler = card,
                type = ABILITY_TYPE_MANUAL,
                modifier = ABILITY_MODIFIER_CHARACTER,
                location = LOCATION_BATTLE_AREA,
                operation = function(self, player)
                    local handler = self:GetHandler()
                    if {{aim}} == nil then handler = nil end
                    Game.RaiseEvent({{trigger}}, REASON_EFFECT, {{aim}}, handler)
                end
            })

        """;

    /// <summary>An optional triggered ability, on the card's own handler, that is offered when <paramref name="trigger"/> is raised.</summary>
    private static string Watch(string trigger, bool field) => $$"""
            Ability.Register({
                source = card,
                handler = card,
                desc = 7,
                type = ABILITY_TYPE_TRIGGERED,
                modifier = ABILITY_MODIFIER_OPTIONAL | ABILITY_MODIFIER_CHARACTER{{(field ? " | ABILITY_MODIFIER_FIELD" : string.Empty)}},
                location = LOCATION_BATTLE_AREA,
                trigger = {{trigger}},
                condition = function() return true end,
                operation = function() end
            })

        """;

    private static string CardScript(string body) => $$"""
        local s, id = GetId()
        function s.initial_function(card)
        {{body}}
        end
        """;

    /// <summary>
    /// Sets up the raiser card (and optionally a bystander), uses the raiser's manual ability once, plays on until the turn player is back
    /// at an open game state, and returns how many times an optional ability was offered.
    /// </summary>
    private static async Task<int> Run(string raiser, string? bystander)
    {
        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        var turnPlayer = new Player(0);
        puzzleHandler.InitializeDuelPuzzle();

        var raiserCard = AddDigimon(puzzleHandler, turnPlayer, RaiserNumber);
        var scripts = new Dictionary<string, string> { [RaiserNumber] = CardScript(raiser) };
        GameCardId? bystanderCard = null;
        if (bystander is not null)
        {
            bystanderCard = AddDigimon(puzzleHandler, turnPlayer, BystanderNumber);
            scripts[BystanderNumber] = CardScript(bystander);
        }

        await setup.LuaScriptRuntime.InitialiseAsync(await EmbeddedScripts.ReadAsync("Initialise.lua"), scripts);
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(raiserCard, RaiserNumber);
        if (bystanderCard is { } bystanderId)
        {
            await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(bystanderId, BystanderNumber);
        }

        // Any ability prompt is answered with the first option.
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellable: Arg.Any<bool>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First()));

        // An optional ability is offered by asking its controller yes or no. Count the offers and decline them.
        var offers = 0;
        setup.MockGameMessageService
            .ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>())
            .Returns(_ =>
            {
                offers++;
                return Task.FromResult(false);
            });

        // Use the manual ability once, then pass. Passing means every triggered ability has been dealt with and the game is open again.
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

        for (var i = 0; i < 50 && !passed; i++)
        {
            await puzzleHandler.HandleAsync();
        }

        Assert.True(used, "The raiser's manual ability should have been offered and used.");
        Assert.True(passed, "The game should have returned to an open state after the event was handled.");
        return offers;
    }

    private static GameCardId AddDigimon(IPuzzleHandler puzzleHandler, Player player, string setId)
    {
        var cardId = puzzleHandler.AddCardToLocation(
            player,
            new Card { SetId = setId, CardType = CardTypes.Digimon, Colour = Colour.Red, CardName = 1, PlayCost = 0, DP = 1000 },
            Location.BattleArea | Location.TopCard);
        puzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
        return cardId;
    }
}