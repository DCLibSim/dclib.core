namespace DCLib.Core.UnitTests.Repositories.GameInstanceRepositoryTests;

using Core.Repositories.GameInstanceRepository;
using Game.Models;

public sealed class RemoveTopCardShould
{
    [Fact]
    public void RemoveTopAndPromoteDigivolutionCard()
    {
        var repo = new GameInstanceRepository();
        var top = new GameCardId();
        var next = new GameCardId();

        var instance = repo.Create(top);
        repo.AddTopCard(instance.FieldIdentifier, next);

        var removed = repo.RemoveTopCard(instance.FieldIdentifier);

        Assert.Equal(next, removed);
        Assert.Equal(top, instance.TopCard);
        Assert.Null(repo.GetInstanceFromCard(next));
        Assert.Equal(instance, repo.GetInstanceFromCard(top));
    }

    [Fact]
    public void ReturnNullWhenNoDigivolutionCards()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        Assert.Null(repo.RemoveTopCard(instance.FieldIdentifier));
    }
}