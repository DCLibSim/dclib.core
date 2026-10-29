namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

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

        Assert.Throws<InvalidGameStateException>(() =>
            repo.MoveCard(new GameCardId(), Location.Hand));
    }
}