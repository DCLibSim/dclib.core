namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using Abstractions.Models;
using Rules.Repositories.GameInstanceRepository;

public sealed class AddLinkedCardShould
{
    [Fact]
    public void AddLinkedCardAndRegisterMap()
    {
        var repo = new GameInstanceRepository();
        var top = new GameCardId();
        var linked = new GameCardId();

        var instance = repo.Create(top);

        var result = repo.AddLinkedCard(instance.FieldIdentifier, linked);

        Assert.True(result);
        Assert.Contains(linked, instance.LinkedCards);
        Assert.Equal(instance, repo.GetInstanceFromCard(linked));
    }

    [Fact]
    public void FailWhenMaximumExceeded()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        instance.MaximumLinkedCards = 0;

        Assert.False(repo.AddLinkedCard(instance.FieldIdentifier, new GameCardId()));
    }

    [Fact]
    public void FailWhenInstanceMissing()
    {
        var repo = new GameInstanceRepository();

        Assert.False(repo.AddLinkedCard(new GameInstanceId(), new GameCardId()));
    }
}