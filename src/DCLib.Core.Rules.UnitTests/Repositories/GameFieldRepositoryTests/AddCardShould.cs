namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

public sealed class AddCardShould
{
    [Fact]
    public void AddCardToCorrectZone()
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var cardId = new GameCardId();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddCard(player, cardId, Location.Hand);

        Assert.Contains(cardId, repo.GetCardsInHand(player));
        Assert.Equal(Location.Hand, repo.GetCardLocation(cardId));
        Assert.Equal(player, repo.GetCardController(cardId));
    }

    [Fact]
    public void Throw_WhenPlayerFieldMissing()
    {
        var repo = new GameFieldRepository();

        Assert.Throws<InvalidGameStateException>(() =>
            repo.AddCard(new Player(), new GameCardId(), Location.Hand));
    }

    [Fact]
    public void Throw_WhenInvalidLocation()
    {
        var repo = new GameFieldRepository();
        var player = new Player();

        repo.AddPlayerField(player, Array.Empty<GameCard>());

        Assert.Throws<InvalidGameStateException>(() =>
            repo.AddCard(player, new GameCardId(), Location.Unknown));
    }
}