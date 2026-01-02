namespace DCLib.Core.UnitTests.Repositories.GameInstanceRepositoryTests;

using Core.Repositories.GameInstanceRepository;
using Game.Models;

public sealed class CreateShould
{
    [Fact]
    public void CreateInstanceAndRegisterTopCard()
    {
        var repo = new GameInstanceRepository();
        var topCard = new GameCardId();

        var instance = repo.Create(topCard);

        Assert.NotNull(repo.Get(instance.FieldIdentifier));
        Assert.Equal(topCard, instance.TopCard);
        Assert.Equal(instance, repo.GetInstanceFromCard(topCard));
    }
}