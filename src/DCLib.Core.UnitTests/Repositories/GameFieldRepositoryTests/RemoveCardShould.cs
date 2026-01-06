namespace DCLib.Core.UnitTests.Repositories.GameFieldRepositoryTests;

using Core.Repositories.GameFieldRepository;
using Data.Types;
using DCLib.Core.Game.Types;
using Game.Models;
using Game.Types;

public sealed class RemoveCardShould
{
    [Fact]
    public void RemoveExistingCard()
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var cardId = new GameCardId();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddCard(player, cardId, Location.Trash);

        repo.RemoveCard(cardId);

        Assert.Equal(Location.Unknown, repo.GetCardLocation(cardId));
        Assert.Null(repo.GetCardController(cardId));
    }

    [Fact]
    public void NotThrow_WhenCardMissing()
    {
        var repo = new GameFieldRepository();

        repo.RemoveCard(new GameCardId());
    }
}