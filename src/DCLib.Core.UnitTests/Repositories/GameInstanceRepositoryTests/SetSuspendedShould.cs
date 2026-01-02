namespace DCLib.Core.UnitTests.Repositories.GameInstanceRepositoryTests;

using Core.Repositories.GameInstanceRepository;
using Game.Models;

public sealed class SetSuspendedShould
{
    [Fact]
    public void UpdateSuspendedState()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        Assert.True(repo.SetSuspended(instance.FieldIdentifier, true));
        Assert.True(instance.Suspended);
    }

    [Fact]
    public void ReturnFalseWhenNoChange()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        Assert.False(repo.SetSuspended(instance.FieldIdentifier, false));
    }

    [Fact]
    public void ReturnFalseWhenInstanceMissing()
    {
        var repo = new GameInstanceRepository();

        Assert.False(repo.SetSuspended(new GameInstanceId(), true));
    }
}