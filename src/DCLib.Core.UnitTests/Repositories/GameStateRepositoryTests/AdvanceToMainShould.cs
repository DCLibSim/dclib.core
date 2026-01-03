namespace DCLib.Core.UnitTests.Repositories.GameStateRepositoryTests;

using Core.Repositories.GameStateRepository;
using Game.Models;

public sealed class AdvanceToMainShould
{
    [Fact]
    public void AdvanceFromBreeding()
    {
        var repository = new GameStateRepository();

        repository.AdvanceToDraw();
        repository.AdvanceToBreeding();
        repository.AdvanceToMain();

        Assert.Equal(TurnPhase.Main, repository.GetTurnPhase());
    }

    [Fact]
    public void ThrowWhenNotInBreeding()
    {
        var repository = new GameStateRepository();

        Assert.Throws<InvalidOperationException>(repository.AdvanceToMain);
    }
}