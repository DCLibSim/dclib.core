namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Core.Repositories.AbilityRepository.Models;
using Game.Models;

public class CheckHandlerActivationCountShould
{
    private readonly AbilityRepository repository = new();

    [Fact]
    public void ReturnsZero_WhenGroupNotRegistered()
    {
        var group = new HandlerEffectGroup(new GameInstanceId(), 0);
        Assert.Equal(0, repository.CheckHandlerActivationCount(group));
    }

    [Fact]
    public void ReturnsCorrectCount_WhenGroupRegisteredMultipleTimes()
    {
        var group = new HandlerEffectGroup(new GameInstanceId(), 0);
        repository.RegisterHandlerActivationCount(group);
        repository.RegisterHandlerActivationCount(group);

        Assert.Equal(2, repository.CheckHandlerActivationCount(group));
    }
}