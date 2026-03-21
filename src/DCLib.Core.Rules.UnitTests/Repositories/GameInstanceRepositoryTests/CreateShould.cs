namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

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