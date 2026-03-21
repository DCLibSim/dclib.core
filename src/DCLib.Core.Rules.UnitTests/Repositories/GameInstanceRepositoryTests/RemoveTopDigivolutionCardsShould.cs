namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

public sealed class RemoveTopDigivolutionCardsShould
{
    [Fact]
    public void RemoveCardsAndUpdateMap()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        var d1 = new GameCardId();
        var d2 = new GameCardId();

        repo.AddTopCard(instance.FieldIdentifier, d1);
        repo.AddTopCard(instance.FieldIdentifier, d2);

        var removed = repo.RemoveTopDigivolutionCards(instance.FieldIdentifier, 1)!;

        Assert.Single(removed);
        Assert.Null(repo.GetInstanceFromCard(removed[0]));
    }

    [Fact]
    public void ReturnNullWhenInstanceMissing()
    {
        var repo = new GameInstanceRepository();

        Assert.Null(repo.RemoveTopDigivolutionCards(new GameInstanceId(), 1));
    }
}