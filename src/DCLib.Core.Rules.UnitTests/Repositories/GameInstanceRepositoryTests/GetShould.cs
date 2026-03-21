namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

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