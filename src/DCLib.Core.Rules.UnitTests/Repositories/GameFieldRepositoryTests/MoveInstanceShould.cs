namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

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