namespace DCLib.Core.UnitTests.Repositories.GameInstanceRepositoryTests;

using Core.Repositories.GameInstanceRepository;
using Game.Models;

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