namespace DCLib.Core.UnitTests.Repositories.GameStateRepositoryTests;

using Core.Repositories.GameStateRepository;
using Game.Models;

public sealed class AdvanceToBreedingShould
{
    [Fact]
    public void AdvanceFromDraw()
    {
        var repository = new GameStateRepository();

        repository.AdvanceToDraw();
        repository.AdvanceToBreeding();

        Assert.Equal(TurnPhase.Breeding, repository.GetTurnPhase());
    }

    [Fact]
    public void ThrowWhenNotInDraw()
    {
        var repository = new GameStateRepository();

        Assert.Throws<InvalidOperationException>(repository.AdvanceToBreeding);
    }
}