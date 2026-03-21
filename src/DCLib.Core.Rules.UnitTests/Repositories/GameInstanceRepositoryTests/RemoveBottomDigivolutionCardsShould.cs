namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

public sealed class RemoveBottomDigivolutionCardsShould
{
    [Fact]
    public void RemoveFromBottomAndUpdateMap()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        var d1 = new GameCardId();
        repo.AddTopCard(instance.FieldIdentifier, d1);

        var removed = repo.RemoveBottomDigivolutionCards(instance.FieldIdentifier, 1)!;

        Assert.Single(removed);
        Assert.Null(repo.GetInstanceFromCard(removed[0]));
    }
}