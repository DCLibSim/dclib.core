namespace DCLib.Core.UnitTests.Repositories.GameInstanceRepositoryTests;

using Core.Repositories.GameInstanceRepository;
using Game.Models;

public sealed class GetValuesShould
{
    [Fact]
    public void ReturnOnlyExistingInstances()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        var result = repo.GetValues(instance.FieldIdentifier, new GameInstanceId());

        Assert.Single(result);
    }
}