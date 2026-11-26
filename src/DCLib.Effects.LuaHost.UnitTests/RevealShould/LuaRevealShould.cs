namespace DCLib.Effects.LuaHost.UnitTests.RevealShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Field;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Effects.LuaHost.Builder;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>
/// Developer requirement (agreed 2026-11-26): <c>Game.RevealCards</c> and <c>Game.UnrevealCards</c> expose the engine's reveal to scripts.
/// A revealed card is not part of its zone's contents (not counted, not targetable) but has not moved. Any zone can be revealed.
/// Each function takes a CardGroup or a single card and returns how many cards changed state.
/// </summary>
public class LuaRevealShould
{
    private static readonly Player Player0 = new(0);

    [Theory]
    [InlineData(Location.Deck, "LOCATION_DECK")]
    [InlineData(Location.Hand, "LOCATION_HAND")]
    [InlineData(Location.Security, "LOCATION_SECURITY")]
    [InlineData(Location.Trash, "LOCATION_TRASH")] // Face-up, but a card in it can still be revealed.
    public async Task RevealAGroupOfCards_TheyLeaveTheZoneContentsButStayLocatedInTheZone(Location zone, string luaZone)
    {
        var setup = await ArrangeAsync();
        var first = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), zone);
        var second = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), zone);

        await RunAsync(setup, $"""
            local cards = Game.GetMatchingCards(nil, 0, {luaZone}, 0)
            REVEALED = Game.RevealCards(cards)
            """);

        Assert.True(GlobalIsTrue(setup, "REVEALED == 2"));
        var query = setup.ServiceProvider.GetRequiredService<IQueryFieldService>();
        Assert.Equal(0, query.GetLocationCardCount(Player0, zone, Location.Unknown));
        Assert.Equal(2, query.GetMatchingCardsForAppliedEffects(Player0, zone, Location.Unknown).Count());
        var fieldRepository = setup.ServiceProvider.GetRequiredService<IGameFieldRepository>();
        Assert.All([first, second], id =>
        {
            Assert.True(fieldRepository.GetCardLocation(id).HasFlag(zone), "A revealed card has not left its zone.");
            Assert.True(fieldRepository.GetCardLocation(id).HasFlag(Location.Revealed));
        });
    }

    [Fact]
    public async Task UnrevealCards_TheyAreInTheZoneContentsAgain()
    {
        var setup = await ArrangeAsync();
        setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);
        setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);
        var query = setup.ServiceProvider.GetRequiredService<IQueryFieldService>();

        await RunAsync(setup, """
            CARDS = Game.GetMatchingCards(nil, 0, LOCATION_HAND, 0)
            REVEALED = Game.RevealCards(CARDS)
            """);
        Assert.Equal(0, query.GetLocationCardCount(Player0, Location.Hand, Location.Unknown));

        await RunAsync(setup, "UNREVEALED = Game.UnrevealCards(CARDS)");

        Assert.True(GlobalIsTrue(setup, "UNREVEALED == 2"));
        Assert.Equal(2, query.GetLocationCardCount(Player0, Location.Hand, Location.Unknown));
    }

    [Fact]
    public async Task CountOnlyTheCardsWhoseStateChanged()
    {
        var setup = await ArrangeAsync();
        setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Deck);
        setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Deck);

        await RunAsync(setup, """
            CARDS = Game.GetMatchingCards(nil, 0, LOCATION_DECK, 0)
            FIRST = Game.RevealCards(CARDS)
            SECOND = Game.RevealCards(CARDS)
            UNREVEALED = Game.UnrevealCards(CARDS)
            AGAIN = Game.UnrevealCards(CARDS)
            """);

        Assert.True(GlobalIsTrue(setup, "FIRST == 2 and SECOND == 0 and UNREVEALED == 2 and AGAIN == 0"));
    }

    private static async Task<LuaPuzzleMockCreator> ArrangeAsync()
    {
        var setup = LuaPuzzleMockCreator.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        await setup.LuaScriptRuntime.InitialiseAsync("Game.LoadScript('Constants.lua')", new Dictionary<string, string>());
        return setup;
    }

    // Runs a script against the state built by ArrangeAsync, so globals set by an earlier call are still there.
    private static Task RunAsync(LuaPuzzleMockCreator setup, string script)
    {
        var state = setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!;
        state.DoString(script);
        return Task.CompletedTask;
    }

    private static bool GlobalIsTrue(LuaPuzzleMockCreator setup, string expression)
    {
        var state = setup.ServiceProvider.GetRequiredService<LuaStateAccessor>().State!;
        return state.DoString($"return ({expression}) and true or false")[0].Read<bool>();
    }

    private static Card NewCard() => new()
    {
        SetId = "TEST-001",
        CardType = CardTypes.Digimon,
        Colour = Colour.Red,
        CardName = 1,
        PlayCost = 1,
        DP = 1000,
    };
}
