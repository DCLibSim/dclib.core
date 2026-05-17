namespace DCLib.Core.Rules.UnitTests.Repositories.GameStateRepositoryTests;

using Abstractions.Types;
using Rules.Repositories.GameStateRepository;

public sealed class AdvanceToMainShould
{
    [Fact]
    public void AdvanceFromBreeding()
    {
        var repository = new GameStateRepository();

        repository.AdvanceToPhase(TurnPhase.Draw);
        repository.AdvanceToPhase(TurnPhase.Breeding);
        repository.AdvanceToPhase(TurnPhase.Main);

        Assert.Equal(TurnPhase.Main, repository.GetTurnPhase());
    }

    [Fact]
    public void NotThrowWhenNotInBreeding()
    {
        var repository = new GameStateRepository();

        // AdvanceToPhase does not validate the current phase
        repository.AdvanceToPhase(TurnPhase.Main);
        Assert.Equal(TurnPhase.Main, repository.GetTurnPhase());
    }
}