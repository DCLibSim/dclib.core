namespace DCLib.Core.UnitTests.Repositories.GameStateRepositoryTests;

using Core.Repositories.GameStateRepository;
using Game.Models;

public sealed class AdvanceToDrawShould
{
    [Fact]
    public void AdvanceFromUnsuspend()
    {
        var repository = new GameStateRepository();

        repository.AdvanceToDraw();

        Assert.Equal(TurnPhase.Draw, repository.GetTurnPhase());
    }

    [Fact]
    public void ThrowWhenNotInUnsuspend()
    {
        var repository = new GameStateRepository();
        repository.AdvanceToDraw();

        Assert.Throws<InvalidOperationException>(repository.AdvanceToDraw);
    }
}