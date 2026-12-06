namespace DCLib.Effects.LuaHost.UnitTests.RevealShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using Xunit;

/// <summary>
/// Developer requirement (agreed 2026-11-26): <c>Game.RevealCards</c> and <c>Game.UnrevealCards</c> expose the engine's reveal to scripts.
/// A revealed card is not part of its zone's contents, so it is not counted and cannot be targeted by <c>Game.GetMatchingCards</c>. Any zone can be revealed.
/// Each function takes a CardGroup or a single card and returns how many cards changed state.
/// These tests only use the Lua API and the public puzzle set-up: what a script can see through <c>Game.GetMatchingCards</c>, and what the functions return.
/// That a revealed card has not moved zones, and that applied effects still reach it, is covered by the engine's own end-to-end tests.
/// </summary>
public class LuaRevealShould
{
    private static readonly Player Player0 = new(0);

    [Theory]
    [InlineData(Location.Deck, "LOCATION_DECK")]
    [InlineData(Location.Hand, "LOCATION_HAND")]
    [InlineData(Location.Security, "LOCATION_SECURITY")]
    [InlineData(Location.Trash, "LOCATION_TRASH")] // Face-up, but a card in it can still be revealed.
    public async Task RevealAGroupOfCards_TheyAreNoLongerPartOfTheZone(Location zone, string luaZone)
    {
        var setup = await ArrangeAsync(zone, cardCount: 2);

        await RunAsync(setup, $"""
            local cards = Game.GetMatchingCards(nil, 0, {luaZone}, 0)
            BEFORE = cards:GetCount()
            REVEALED = Game.RevealCards(cards)
            AFTER = Game.GetMatchingCards(nil, 0, {luaZone}, 0):GetCount()
            """);

        Assert.True(GlobalIsTrue(setup, "BEFORE == 2 and REVEALED == 2 and AFTER == 0"));
    }

    [Fact]
    public async Task UnrevealCards_TheyArePartOfTheZoneAgain()
    {
        var setup = await ArrangeAsync(Location.Hand, cardCount: 2);

        await RunAsync(setup, """
            local cards = Game.GetMatchingCards(nil, 0, LOCATION_HAND, 0)
            Game.RevealCards(cards)
            WHILE_REVEALED = Game.GetMatchingCards(nil, 0, LOCATION_HAND, 0):GetCount()
            UNREVEALED = Game.UnrevealCards(cards)
            AFTER = Game.GetMatchingCards(nil, 0, LOCATION_HAND, 0):GetCount()
            """);

        Assert.True(GlobalIsTrue(setup, "WHILE_REVEALED == 0 and UNREVEALED == 2 and AFTER == 2"));
    }

    [Fact]
    public async Task RevealASingleCard_OnlyThatCardLeavesTheZone()
    {
        var setup = await ArrangeAsync(Location.Deck, cardCount: 3);

        await RunAsync(setup, """
            local top = Game.GetMatchingCards(nil, 0, LOCATION_DECK, 0)[1]
            REVEALED = Game.RevealCards(top)
            AFTER = Game.GetMatchingCards(nil, 0, LOCATION_DECK, 0):GetCount()
            UNREVEALED = Game.UnrevealCards(top)
            RESTORED = Game.GetMatchingCards(nil, 0, LOCATION_DECK, 0):GetCount()
            """);

        Assert.True(GlobalIsTrue(setup, "REVEALED == 1 and AFTER == 2 and UNREVEALED == 1 and RESTORED == 3"));
    }

    [Fact]
    public async Task RevealTheNextTopCardOfTheDeckEachTime()
    {
        var setup = await ArrangeAsync(Location.Deck, cardCount: 3);

        await RunAsync(setup, """
            local first = Game.GetMatchingCards(nil, 0, LOCATION_DECK, 0)[1]
            Game.RevealCards(first)
            local second = Game.GetMatchingCards(nil, 0, LOCATION_DECK, 0)[1]
            Game.RevealCards(second)
            local third = Game.GetMatchingCards(nil, 0, LOCATION_DECK, 0)[1]
            DIFFERENT = first ~= second and second ~= third and first ~= third
            REMAINING = Game.GetMatchingCards(nil, 0, LOCATION_DECK, 0):GetCount()
            """);

        Assert.True(GlobalIsTrue(setup, "DIFFERENT and REMAINING == 1"));
    }

    [Fact]
    public async Task CountOnlyTheCardsWhoseStateChanged()
    {
        var setup = await ArrangeAsync(Location.Deck, cardCount: 2);

        await RunAsync(setup, """
            local cards = Game.GetMatchingCards(nil, 0, LOCATION_DECK, 0)
            FIRST = Game.RevealCards(cards)
            SECOND = Game.RevealCards(cards)
            UNREVEALED = Game.UnrevealCards(cards)
            AGAIN = Game.UnrevealCards(cards)
            """);

        Assert.True(GlobalIsTrue(setup, "FIRST == 2 and SECOND == 0 and UNREVEALED == 2 and AGAIN == 0"));
    }

    private static async Task<LuaPuzzleMockCreator> ArrangeAsync(Location zone, int cardCount)
    {
        var setup = LuaPuzzleMockCreator.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        for (var i = 0; i < cardCount; i++)
        {
            setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), zone);
        }

        // Constants.lua is the only script needed, for the LOCATION_* constants.
        await setup.LuaScriptRuntime.InitialiseAsync("Game.LoadScript('Constants.lua')", new Dictionary<string, string>());
        return setup;
    }

    // Runs a script against the Lua state built by ArrangeAsync, so the globals it sets can be read afterwards.
    private static Task RunAsync(LuaPuzzleMockCreator setup, string script)
    {
        setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!.DoString(script);
        return Task.CompletedTask;
    }

    private static bool GlobalIsTrue(LuaPuzzleMockCreator setup, string expression) =>
        setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!
            .DoString($"return ({expression}) and true or false")[0].Read<bool>();

    private static Card NewCard() => new()
    {
        SetId = "TEST-001",
        CardType = CardTypes.Digimon,
        CharacterColour = Colour.Red,
        CardName = 1,
        PlayCost = 1,
        Dp = 1000,
    };
}