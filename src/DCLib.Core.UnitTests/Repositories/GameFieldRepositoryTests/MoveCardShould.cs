namespace DCLib.Core.UnitTests.Repositories.GameFieldRepositoryTests;

using Core.Repositories.GameFieldRepository;
using Data.Types;
using DCLib.Core.Game.Types;
using Game.Models;
using Game.Types;

public sealed class MoveCardShould
{
    [Fact]
    public void MoveCardBetweenZones()
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var cardId = new GameCardId();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddCard(player, cardId, Location.Deck);

        repo.MoveCard(cardId, Location.Hand);

        Assert.DoesNotContain(cardId, repo.GetCardsInDeck(player));
        Assert.Contains(cardId, repo.GetCardsInHand(player));
    }

    [Fact]
    public void Throw_WhenCardNotFound()
    {
        var repo = new GameFieldRepository();

        Assert.Throws<InvalidOperationException>(() =>
            repo.MoveCard(new GameCardId(), Location.Hand));
    }
}