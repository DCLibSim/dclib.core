namespace DCLib.Core.UnitTests.Repositories.GameStateRepositoryTests;

using Core.Repositories.GameStateRepository;
using Data.Types;
using Game.Models;

public sealed class GameStateGettersShould
{
    [Fact]
    public void ReturnDefaultTurnPhase()
    {
        var repository = new GameStateRepository();

        Assert.Equal(TurnPhase.Unsuspend, repository.GetTurnPhase());
    }

    [Fact]
    public void ReturnInitialTurnCountAsZero()
    {
        var repository = new GameStateRepository();

        Assert.Equal(0, repository.GetTurnCount());
    }

    [Fact]
    public void ReturnCurrentTurnPlayer()
    {
        var repository = new GameStateRepository();

        var player = repository.GetTurnPlayer();

        Assert.True(player == new Player(0) || player == new Player(1));
    }
}