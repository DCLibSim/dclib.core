namespace DCLib.Core.UnitTests.Repositories.GameFieldRepositoryTests;

using Core.Repositories.GameFieldRepository;
using Data.Types;
using DCLib.Core.Game.Types;
using Game.Models;
using Game.Types;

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

        Assert.Throws<InvalidOperationException>(() =>
            repo.AddCard(new Player(), new GameCardId(), Location.Hand));
    }

    [Fact]
    public void Throw_WhenInvalidLocation()
    {
        var repo = new GameFieldRepository();
        var player = new Player();

        repo.AddPlayerField(player, Array.Empty<GameCard>());

        Assert.Throws<InvalidOperationException>(() =>
            repo.AddCard(player, new GameCardId(), Location.Unknown));
    }
}