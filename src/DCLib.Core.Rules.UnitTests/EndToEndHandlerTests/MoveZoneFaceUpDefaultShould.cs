namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;

using AtomicActions.Move;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using Mocking;
using Xunit;

/// <summary>
/// Developer requirement (agreed 2026-11-25): every zone has a default face-up state, and a card takes it as soon as it moves there.
/// Deck, Digi-Egg deck, hand and security are face-down. The trash and the field are face-up.
/// </summary>
public class MoveZoneFaceUpDefaultShould
{
    private static readonly Player Player0 = new(0);

    [Theory]
    [InlineData(Location.Deck, false)]
    [InlineData(Location.Hand, false)]
    [InlineData(Location.Security, false)]
    [InlineData(Location.Trash, true)]
    [InlineData(Location.BattleArea | Location.TopCard, true)]
    public void CreatedCardStartsWithTheDefaultOfItsZone(Location zone, bool expectedFaceUp)
    {
        var setup = Create();

        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), zone);

        Assert.Equal(expectedFaceUp, Get(setup, cardId).IsFaceup);
    }

    [Theory]
    [InlineData(Location.Trash, Location.Hand, false)]
    [InlineData(Location.Trash, Location.Security, false)]
    [InlineData(Location.Hand, Location.Trash, true)]
    [InlineData(Location.Security, Location.Trash, true)]
    public async Task MovedCardTakesTheDefaultOfTheNewZone(Location from, Location to, bool expectedFaceUp)
    {
        // The card is set to the opposite of the new default first, so the test fails if the old state is simply carried over.
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), from);
        setup.GetRequiredService<IGameCardRepository>().SetFaceUp(cardId, !expectedFaceUp);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();
        var card = Get(setup, cardId);

        var moved = to switch
        {
            Location.Hand => await moveZoneService.AddToHand([card]),
            Location.Security => await moveZoneService.AddToSecurity([card]),
            Location.Trash => moveZoneService.TrashCards([card]),
            _ => throw new ArgumentOutOfRangeException(nameof(to), to, "Only Hand, Security and Trash are covered."),
        };

        Assert.Equal(1, moved);
        Assert.Equal(expectedFaceUp, Get(setup, cardId).IsFaceup);
    }

    [Theory]
    [InlineData(Location.Hand, CardFacing.Default, false)]
    [InlineData(Location.Hand, CardFacing.FaceUp, true)]
    [InlineData(Location.Hand, CardFacing.FaceDown, false)]
    [InlineData(Location.Trash, CardFacing.Default, false)]
    [InlineData(Location.Trash, CardFacing.FaceUp, true)]
    [InlineData(Location.Trash, CardFacing.FaceDown, false)]
    public async Task AddToSecurityPlacesTheCardWithTheRequestedFacing(Location from, CardFacing facing, bool expectedFaceUp)
    {
        // Default means the default of security (face-down). FaceUp and FaceDown override it as soon as the card has moved.
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), from);
        var moveZoneService = setup.GetRequiredService<MoveZoneService>();

        var moved = await moveZoneService.AddToSecurity([Get(setup, cardId)], facing: facing);

        Assert.Equal(1, moved);
        Assert.True(setup.GetRequiredService<IGameFieldRepository>().GetCardLocation(cardId).HasFlag(Location.Security));
        Assert.Equal(expectedFaceUp, Get(setup, cardId).IsFaceup);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(CardFacing.FaceUp, true)]
    [InlineData(CardFacing.FaceDown, false)]
    public async Task AddSecurityFromTheGameStateServicePassesTheFacingThrough(CardFacing? facing, bool expectedFaceUp)
    {
        // The public service is what Lua calls, so the facing has to reach the move through it. Null means the default of security.
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);

        var moved = await setup.GetRequiredService<IGameStateService>().AddSecurity([cardId], Player0, Reason.Effect, facing: facing);

        Assert.Equal(1, moved);
        Assert.Equal(expectedFaceUp, Get(setup, cardId).IsFaceup);
    }

    [Fact]
    public void CardMovedOntoTheFieldIsFaceUp()
    {
        var setup = Create();
        var cardId = setup.PuzzleHandler.AddCardToLocation(Player0, NewCard(), Location.Hand);
        Assert.False(Get(setup, cardId).IsFaceup);

        setup.PuzzleHandler.CreateCharacterOnField(Player0, cardId, Location.BattleArea);

        Assert.True(Get(setup, cardId).IsFaceup);
    }

    private static PuzzleHandlerMockCreation Create()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        return setup;
    }

    private static Card NewCard() => new()
    {
        SetId = "TEST-001",
        CardType = CardTypes.Digimon,
        CharacterColour = Colour.Red,
        CardName = 1,
        PlayCost = 1,
        Dp = 1000,
    };

    private static GameCard Get(PuzzleHandlerMockCreation setup, GameCardId cardId) =>
        setup.GetRequiredService<IGameCardRepository>().Get(cardId)!;
}
