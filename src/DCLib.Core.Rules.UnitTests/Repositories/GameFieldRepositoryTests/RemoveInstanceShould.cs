namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

public sealed class RemoveInstanceShould
{
    [Fact]
    public void RemoveInstanceFromBattleArea()
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var instanceId = new GameInstanceId();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddInstance(player, instanceId, Location.BattleArea);

        repo.RemoveInstance(instanceId);

        Assert.Equal(Location.Unknown, repo.GetInstanceLocation(instanceId));
        Assert.Null(repo.GetInstanceController(instanceId));
    }

    [Fact]
    public void NotThrow_WhenInstanceMissing()
    {
        var repo = new GameFieldRepository();

        repo.RemoveInstance(new GameInstanceId());
    }
}