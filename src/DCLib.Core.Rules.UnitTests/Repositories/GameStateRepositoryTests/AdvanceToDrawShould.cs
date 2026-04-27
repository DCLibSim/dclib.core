namespace DCLib.Core.Rules.UnitTests.Repositories.GameStateRepositoryTests;

using Abstractions.Types;
using Rules.Repositories.GameStateRepository;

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