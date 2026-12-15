namespace DCLib.Core.Rules.UnitTests.Services;

using Abstractions.Types;
using AtomicActions.Move;
using Data;
using Data.Types;
using Rules.Repositories.GameFieldRepository;
using UnitTests.EndToEndHandlerTests.Mocking;
using Xunit;

public sealed class DrawCardsShould
{
    [Fact]
    public async Task SkipARevealedCardAtTheTopOfTheDeck()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var player = new Player(0);
        var revealedCardId = setup.PuzzleHandler.AddCardToLocation(player, CreateCard("BT1-001"), Location.Deck);
        var nextCardId = setup.PuzzleHandler.AddCardToLocation(player, CreateCard("BT1-002"), Location.Deck);
        var gameFieldRepository = setup.GetRequiredService<IGameFieldRepository>();

        Assert.True(gameFieldRepository.RevealCard(revealedCardId));

        var drawn = await setup.GetRequiredService<MoveZoneService>().DrawCards(player, 1);

        Assert.Equal(1, drawn);
        Assert.Equal(Location.Deck | Location.Revealed, gameFieldRepository.GetCardLocation(revealedCardId));
        Assert.Equal(Location.Hand, gameFieldRepository.GetCardLocation(nextCardId));
    }

    private static Card CreateCard(string setId) => new()
    {
        SetId = setId,
        CardType = CardTypes.Digimon,
        CharacterColour = Colour.Red,
        CardName = 1,
        PlayCost = 1,
        Dp = 1000,
    };
}
