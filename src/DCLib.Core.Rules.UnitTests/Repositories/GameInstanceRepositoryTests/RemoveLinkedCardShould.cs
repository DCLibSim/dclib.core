namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

public sealed class RemoveLinkedCardShould
{
    [Fact]
    public void RemoveLinkedCardAndMap()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());
        var linked = new GameCardId();

        repo.AddLinkedCard(instance.FieldIdentifier, linked);

        Assert.True(repo.RemoveLinkedCard(instance.FieldIdentifier, linked));
        Assert.Null(repo.GetInstanceFromCard(linked));
    }
}