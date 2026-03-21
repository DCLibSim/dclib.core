namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

public sealed class GetAllShould
{
    [Fact]
    public void ReturnAllInstances()
    {
        var repo = new GameInstanceRepository();

        repo.Create(new GameCardId());
        repo.Create(new GameCardId());

        Assert.Equal(2, repo.GetAll().Count());
    }
}