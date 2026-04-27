namespace DCLib.Core.Rules.UnitTests.Repositories.GameStateRepositoryTests;

using Abstractions.Types;
using Rules.Repositories.GameStateRepository;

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