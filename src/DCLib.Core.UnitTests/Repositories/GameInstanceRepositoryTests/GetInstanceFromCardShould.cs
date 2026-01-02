namespace DCLib.Core.UnitTests.Repositories.GameInstanceRepositoryTests;

using Core.Repositories.GameInstanceRepository;
using Game.Models;

public sealed class GetInstanceFromCardShould
{
    [Fact]
    public void ReturnInstanceWhenMapped()
    {
        var repo = new GameInstanceRepository();
        var top = new GameCardId();

        var instance = repo.Create(top);

        Assert.Equal(instance, repo.GetInstanceFromCard(top));
    }

    [Fact]
    public void ReturnNullWhenUnmapped()
    {
        var repo = new GameInstanceRepository();

        Assert.Null(repo.GetInstanceFromCard(new GameCardId()));
    }
}