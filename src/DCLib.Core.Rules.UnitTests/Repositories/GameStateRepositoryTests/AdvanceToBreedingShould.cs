namespace DCLib.Core.Rules.UnitTests.Repositories.GameStateRepositoryTests;

using Abstractions.Types;
using Rules.Repositories.GameStateRepository;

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