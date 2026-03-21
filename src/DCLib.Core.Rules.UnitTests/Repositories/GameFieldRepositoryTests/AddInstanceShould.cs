namespace DCLib.Core.Rules.UnitTests.Repositories.GameFieldRepositoryTests;

using Abstractions.Models;
using Abstractions.Types;
using Rules.Repositories.GameFieldRepository;

public sealed class AddInstanceShould
{
    [Fact]
    public void AddInstanceToBreedingArea()
    {
        var repo = new GameFieldRepository();
        var player = new Player();
        var instanceId = new GameInstanceId();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddInstance(player, instanceId, Location.BreedingArea);

        Assert.Equal(Location.BreedingArea, repo.GetInstanceLocation(instanceId));
        Assert.Equal(player, repo.GetInstanceController(instanceId));
    }

    [Fact]
    public void Throw_WhenBreedingAreaOccupied()
    {
        var repo = new GameFieldRepository();
        var player = new Player();

        repo.AddPlayerField(player, Array.Empty<GameCard>());
        repo.AddInstance(player, new GameInstanceId(), Location.BreedingArea);

        Assert.Throws<InvalidOperationException>(() =>
            repo.AddInstance(player, new GameInstanceId(), Location.BreedingArea));
    }

    [Fact]
    public void Throw_WhenInvalidLocation()
    {
        var repo = new GameFieldRepository();
        var player = new Player();

        repo.AddPlayerField(player, Array.Empty<GameCard>());

        Assert.Throws<InvalidOperationException>(() =>
            repo.AddInstance(player, new GameInstanceId(), Location.Hand));
    }
}