namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

public sealed class AddTopCardShould
{
    [Fact]
    public void AddTopCardAndUpdateMaps()
    {
        var repo = new GameInstanceRepository();
        var top = new GameCardId();
        var newTop = new GameCardId();

        var instance = repo.Create(top);

        var result = repo.AddTopCard(instance.FieldIdentifier, newTop);

        Assert.True(result);
        Assert.Equal(newTop, instance.TopCard);
        Assert.Contains(top, instance.DigivolutionCards);
        Assert.Equal(instance, repo.GetInstanceFromCard(newTop));
        Assert.Equal(instance, repo.GetInstanceFromCard(top));
    }

    [Fact]
    public void ReturnFalseWhenInstanceMissing()
    {
        var repo = new GameInstanceRepository();

        Assert.False(repo.AddTopCard(new GameInstanceId(), new GameCardId()));
    }
}