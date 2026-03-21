namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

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