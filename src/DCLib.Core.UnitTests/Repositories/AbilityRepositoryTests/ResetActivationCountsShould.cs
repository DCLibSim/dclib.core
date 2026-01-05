namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Core.Repositories.AbilityRepository.Models;
using Data.Types;
using Game.Models;

public class ResetActivationCountsShould
{
    private readonly AbilityRepository repository = new();

    [Fact]
    public void ResetsHandlerAndGlobalActivationCounts()
    {
        var handler = new HandlerEffectGroup(new GameInstanceId(), 0);
        var global = new GlobalEffectGroup("T-001", 0);

        repository.RegisterHandlerActivationCount(handler, new(ResetEvent.TurnEnd, 0));
        repository.RegisterGlobalActivationCount(global, new(ResetEvent.TurnEnd, 0));

        var result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        Assert.True(result);

        Assert.Equal(0, repository.CheckHandlerActivationCount(handler));
    }

    [Fact]
    public void ReturnsFalse_WhenNothingToReset()
    {
        var result = repository.ResetActivationCounts(ResetEvent.TurnEnd);
        Assert.False(result);
    }
}