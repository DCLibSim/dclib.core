namespace DCLib.Core.UnitTests.Repositories.GameFieldRepositoryTests;

using Core.Repositories.GameFieldRepository;
using Data.Types;
using DCLib.Core.Game.Types;
using Game.Models;
using Game.Types;

public sealed class MoveInstanceShould
{
    [Fact]
    public void MoveInstanceFromBreedingToBattle()
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var instanceId = new GameInstanceId();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddInstance(player, instanceId, Location.BreedingArea);

        repo.MoveInstance(instanceId, Location.BattleArea);

        Assert.Equal(Location.BattleArea, repo.GetInstanceLocation(instanceId));
    }

    [Fact]
    public void Throw_WhenInstanceMissing()
    {
        var repo = new GameFieldRepository();

        Assert.Throws<InvalidOperationException>(() =>
            repo.MoveInstance(new GameInstanceId(), Location.BattleArea));
    }
}