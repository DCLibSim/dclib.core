namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

public sealed class RevealCardShould
{
    [Theory]
    [InlineData(Location.Deck)]
    [InlineData(Location.DigiEggDeck)]
    [InlineData(Location.Hand)]
    [InlineData(Location.Security)]
    [InlineData(Location.Trash)] // A face-up zone, but a card in it can still be revealed.
    public void KeepTheZoneInTheLocationAndAddTheRevealedFlag(Location zone)
    {
        var (repo, _, cardId) = Create(zone);

        Assert.True(repo.RevealCard(cardId));

        var location = repo.GetCardLocation(cardId);
        Assert.True(location.HasFlag(zone));
        Assert.True(location.HasFlag(Location.Revealed));
    }

    [Theory]
    [InlineData(Location.Deck)]
    [InlineData(Location.Hand)]
    [InlineData(Location.Security)]
    [InlineData(Location.Trash)]
    public void ExcludeTheRevealedCardFromItsZoneButNotTheOtherCards(Location zone)
    {
        var (repo, player, cardId) = Create(zone);
        var otherId = new GameCardId();
        repo.AddCard(player, otherId, zone);

        repo.RevealCard(cardId);

        var contents = Contents(repo, player, zone).ToList();
        Assert.DoesNotContain(cardId, contents);
        Assert.Equal([otherId], contents);
    }

    [Fact]
    public void ReturnTheCardToTheSamePositionWhenUnrevealed()
    {
        var (repo, player, topId) = Create(Location.Deck);
        var middleId = new GameCardId();
        var bottomId = new GameCardId();
        repo.AddCard(player, middleId, Location.Deck);
        repo.AddCard(player, bottomId, Location.Deck);

        repo.RevealCard(middleId);
        Assert.Equal([topId, bottomId], repo.GetCardsInDeck(player));
        Assert.True(repo.UnrevealCard(middleId));

        Assert.Equal([topId, middleId, bottomId], repo.GetCardsInDeck(player));
        Assert.Equal(Location.Deck, repo.GetCardLocation(middleId));
    }

    [Fact]
    public void EndTheRevealWhenTheCardMoves()
    {
        var (repo, player, cardId) = Create(Location.Security);
        repo.RevealCard(cardId);

        repo.MoveCard(cardId, Location.Hand);

        Assert.Equal(Location.Hand, repo.GetCardLocation(cardId));
        Assert.Contains(cardId, repo.GetCardsInHand(player));
        Assert.DoesNotContain(cardId, repo.GetCardsInSecurity(player));
    }

    [Fact]
    public void RemoveARevealedCardFromItsZone()
    {
        var (repo, player, cardId) = Create(Location.Hand);
        repo.RevealCard(cardId);

        Assert.True(repo.RemoveCard(cardId));

        Assert.Equal(Location.Unknown, repo.GetCardLocation(cardId));
        Assert.Empty(repo.GetCardsInHand(player));
    }

    [Fact]
    public void NotReveal_ACardThatIsAlreadyRevealed()
    {
        var (repo, _, cardId) = Create(Location.Hand);
        Assert.True(repo.RevealCard(cardId));

        Assert.False(repo.RevealCard(cardId));
    }

    [Fact]
    public void NotReveal_ACardThatDoesNotExist()
    {
        var repo = new GameFieldRepository();

        Assert.False(repo.RevealCard(new GameCardId()));
    }

    [Theory]
    [InlineData(Location.BattleArea | Location.TopCard)]
    [InlineData(Location.BattleArea | Location.DigivolutionCard)]
    [InlineData(Location.BattleArea | Location.LinkedCard)]
    [InlineData(Location.BreedingArea | Location.TopCard)]
    [InlineData(Location.Playing | Location.TopCard)]
    public void RevealACardInACharactersStack(Location location)
    {
        var (repo, _, cardId) = Create(location);

        Assert.True(repo.RevealCard(cardId));

        var revealed = repo.GetCardLocation(cardId);
        Assert.True(revealed.HasFlag(location));
        Assert.True(revealed.HasFlag(Location.Revealed));
        Assert.True(repo.UnrevealCard(cardId));
        Assert.Equal(location, repo.GetCardLocation(cardId));
    }

    [Fact]
    public void NotUnreveal_ACardThatIsNotRevealed()
    {
        var (repo, _, cardId) = Create(Location.Hand);

        Assert.False(repo.UnrevealCard(cardId));
        Assert.False(repo.UnrevealCard(new GameCardId()));
    }

    [Fact]
    public void NeverRevealACardJustBecauseItWasAddedWithTheFlag()
    {
        var (repo, player, _) = Create(Location.Hand);
        var addedId = new GameCardId();

        repo.AddCard(player, addedId, Location.Hand | Location.Revealed);

        Assert.Contains(addedId, repo.GetCardsInHand(player));
        Assert.False(repo.GetCardLocation(addedId).HasFlag(Location.Revealed));
    }

    private static (GameFieldRepository Repo, Player Player, GameCardId CardId) Create(Location zone)
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var cardId = new GameCardId();
        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddCard(player, cardId, zone);
        return (repo, player, cardId);
    }

    private static IEnumerable<GameCardId> Contents(GameFieldRepository repo, Player player, Location zone) => zone switch
    {
        Location.Deck => repo.GetCardsInDeck(player),
        Location.Hand => repo.GetCardsInHand(player),
        Location.Security => repo.GetCardsInSecurity(player),
        Location.Trash => repo.GetCardsInTrash(player),
        _ => throw new ArgumentOutOfRangeException(nameof(zone), zone, null),
    };
}
