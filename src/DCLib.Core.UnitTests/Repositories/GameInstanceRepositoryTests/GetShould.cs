namespace DCLib.Core.UnitTests.Repositories.GameInstanceRepositoryTests;

using Core.Repositories.GameInstanceRepository;
using Game.Models;

public sealed class GetShould
{
    [Fact]
    public void ReturnInstanceWhenExists()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        Assert.Equal(instance, repo.Get(instance.FieldIdentifier));
    }

    [Fact]
    public void ReturnNullWhenMissing()
    {
        var repo = new GameInstanceRepository();

        Assert.Null(repo.Get(new GameInstanceId()));
    }
}