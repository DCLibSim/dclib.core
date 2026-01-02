namespace DCLib.Core.UnitTests.Repositories.GameInstanceRepositoryTests;

using Core.Repositories.GameInstanceRepository;
using Game.Models;

public sealed class RemoveDigivolutionCardShould
{
    [Fact]
    public void RemoveSpecificCardAndMap()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());
        var card = new GameCardId();
        var card2 = new GameCardId();

        repo.AddTopCard(instance.FieldIdentifier, card);
        repo.AddTopCard(instance.FieldIdentifier, card2);

        Assert.True(repo.RemoveDigivolutionCard(instance.FieldIdentifier, card));
        Assert.Null(repo.GetInstanceFromCard(card));
    }
}