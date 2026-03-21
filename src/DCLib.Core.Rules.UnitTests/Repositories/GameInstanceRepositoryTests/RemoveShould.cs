namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

public sealed class RemoveShould
{
    [Fact]
    public void RemoveInstanceAndAllCardsFromMap()
    {
        var repo = new GameInstanceRepository();
        var top = new GameCardId();
        var digivolve = new GameCardId();
        var linked = new GameCardId();

        var instance = repo.Create(top);
        repo.AddTopCard(instance.FieldIdentifier, digivolve);
        repo.AddLinkedCard(instance.FieldIdentifier, linked);

        Assert.True(repo.Remove(instance.FieldIdentifier));
        Assert.Null(repo.Get(instance.FieldIdentifier));
        Assert.Null(repo.GetInstanceFromCard(top));
        Assert.Null(repo.GetInstanceFromCard(digivolve));
        Assert.Null(repo.GetInstanceFromCard(linked));
    }

    [Fact]
    public void ReturnFalseWhenMissing()
    {
        var repo = new GameInstanceRepository();

        Assert.False(repo.Remove(new GameInstanceId()));
    }
}