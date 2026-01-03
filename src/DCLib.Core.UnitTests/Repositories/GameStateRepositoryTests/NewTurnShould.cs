namespace DCLib.Core.UnitTests.Repositories.GameStateRepositoryTests;

using Core.Repositories.GameStateRepository;
using Game.Models;

public sealed class NewTurnShould
{
    [Fact]
    public void IncrementTurnCount()
    {
        var repository = new GameStateRepository();

        repository.NewTurn();

        Assert.Equal(1, repository.GetTurnCount());
    }

    [Fact]
    public void SwitchTurnPlayer()
    {
        var repository = new GameStateRepository();

        var firstPlayer = repository.GetTurnPlayer();
        repository.NewTurn();

        Assert.NotEqual(firstPlayer, repository.GetTurnPlayer());
    }

    [Fact]
    public void ResetTurnPhaseToUnsuspend()
    {
        var repository = new GameStateRepository();

        repository.AdvanceToDraw();
        repository.NewTurn();

        Assert.Equal(TurnPhase.Unsuspend, repository.GetTurnPhase());
    }
}