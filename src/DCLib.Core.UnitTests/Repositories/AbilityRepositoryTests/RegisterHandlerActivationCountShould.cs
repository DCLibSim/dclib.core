namespace DCLib.Core.UnitTests.Repositories.AbilityRepositoryTests;

using Core.Repositories.AbilityRepository;
using Core.Repositories.AbilityRepository.Models;
using Data.Types;
using DCLib.Core.Game.Types;
using Game.Models;

public class RegisterHandlerActivationCountShould
{
    private readonly AbilityRepository repository = new();

    [Fact]
    public void IncrementsCount_WhenCalled()
    {
        // Arrange
        var group = new HandlerEffectGroup(new GameInstanceId(), 0);
        
        // Act
        repository.RegisterHandlerActivationCount(group);

        // Assert
        Assert.Equal(1, repository.CheckHandlerActivationCount(group));
    }

    [Fact]
    public void RegistersResetEvent_AndResetsCount()
    {
        // Arrange
        var group = new HandlerEffectGroup(new GameInstanceId(), 0);
        
        // Act
        repository.RegisterHandlerActivationCount(group, new(ResetEvent.TurnEnd, 0));

        // Assert
        Assert.Equal(1, repository.CheckHandlerActivationCount(group));

        repository.ResetActivationCounts(ResetEvent.TurnEnd);
        Assert.Equal(0, repository.CheckHandlerActivationCount(group));
    }
}