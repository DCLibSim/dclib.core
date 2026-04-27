namespace DCLib.Core.Rules.UnitTests.Repositories.GameCharacterRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameCharacterRepository;

public sealed class GetAllShould
{
    [Fact]
    public void ReturnAllInstances()
    {
        var repo = new GameCharacterRepository();

        repo.Create(new GameCardId());
        repo.Create(new GameCardId());

        Assert.Equal(2, repo.GetAll().Count());
    }
}