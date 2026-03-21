namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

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