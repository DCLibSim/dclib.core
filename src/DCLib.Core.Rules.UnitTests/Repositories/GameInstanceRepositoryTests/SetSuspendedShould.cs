namespace DCLib.Core.Rules.UnitTests.Repositories.GameInstanceRepositoryTests;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.GameInstanceRepository;

public sealed class SetSuspendedShould
{
    [Fact]
    public void UpdateSuspendedState()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        Assert.True(repo.SetSuspended(instance.FieldIdentifier, Position.Suspended));
        Assert.Equal(Position.Suspended, instance.Suspended);
    }

    [Fact]
    public void ReturnFalseWhenNoChange()
    {
        var repo = new GameInstanceRepository();
        var instance = repo.Create(new GameCardId());

        Assert.False(repo.SetSuspended(instance.FieldIdentifier, Position.Unsuspended));
    }

    [Fact]
    public void ReturnFalseWhenInstanceMissing()
    {
        var repo = new GameInstanceRepository();

        Assert.False(repo.SetSuspended(new GameInstanceId(), Position.Suspended));
    }
}