namespace DCLib.Core.UnitTests.Repositories.GameInstanceRepositoryTests;

using Core.Repositories.GameInstanceRepository;
using Game.Models;

public sealed class GetLinkedCardsShould
{
    [Fact]
    public void ReturnLinkedCards()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());
        var linked = new GameCardId();

        repo.AddLinkedCard(instance.FieldIdentifier, linked);

        Assert.Contains(linked, repo.GetLinkedCards(instance.FieldIdentifier)!);
    }

    [Fact]
    public void ReturnNullWhenInstanceMissing()
    {
        var repo = new GameInstanceRepository();

        Assert.Null(repo.GetLinkedCards(new GameInstanceId()));
    }
}